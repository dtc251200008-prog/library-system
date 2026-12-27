using System.Text.Json.Serialization;
using Library.Api;
using Library.Shared;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddDbContext<LibraryDbContext>(o =>
    o.UseNpgsql(builder.Configuration.GetConnectionString("Default")));

builder.Services.AddSingleton<ReservationPublisher>();
// Trả trạng thái dạng chữ ("Pending") thay vì số
builder.Services.ConfigureHttpJsonOptions(o =>
    o.SerializerOptions.Converters.Add(new JsonStringEnumConverter()));

var app = builder.Build();
app.UseDefaultFiles();
app.UseStaticFiles();
await InitDatabaseAsync(app);

// Danh sách sách, lọc theo tên hoặc tác giả: /books?q=...
app.MapGet("/books", async (string? q, LibraryDbContext db) =>
{
    var books = db.Books.AsNoTracking();
    if (!string.IsNullOrWhiteSpace(q))
        books = books.Where(b => EF.Functions.ILike(b.Title, $"%{q}%")
                              || EF.Functions.ILike(b.Author, $"%{q}%"));
    return await books.OrderBy(b => b.Id).ToListAsync();
});

app.MapGet("/books/{id:int}", async (int id, LibraryDbContext db) =>
    await db.Books.FindAsync(id) is { } book
        ? Results.Ok(book)
        : Results.NotFound(new { message = $"Không tìm thấy sách {id}" }));

app.MapGet("/books/{id:int}/availability", async (int id, LibraryDbContext db) =>
    await db.Books.FindAsync(id) is { } book
        ? Results.Ok(new { bookId = book.Id, book.TotalCopies, book.AvailableCopies, isAvailable = book.AvailableCopies > 0 })
        : Results.NotFound(new { message = $"Không tìm thấy sách {id}" }));

app.MapPost("/reservations", async (CreateReservationRequest request, LibraryDbContext db,
    ReservationPublisher publisher, ILogger<Program> logger) =>
{
    if (await db.Users.FindAsync(request.UserId) is null)
        return Results.NotFound(new { message = $"Không tìm thấy người dùng {request.UserId}" });
    if (await db.Books.FindAsync(request.BookId) is null)
        return Results.NotFound(new { message = $"Không tìm thấy sách {request.BookId}" });

    var now = DateTime.UtcNow;
    var reservation = new Reservation
    {
        Id = Guid.NewGuid(),
        UserId = request.UserId,
        BookId = request.BookId,
        Status = ReservationStatus.Pending,
        CreatedAt = now,
        UpdatedAt = now
    };
    db.Reservations.Add(reservation);
    await db.SaveChangesAsync();

    try
    {
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(5));
        await publisher.PublishAsync(new ReservationRequested(reservation.Id), timeout.Token);
    }
    catch (Exception ex)
    {
        // Không gửi được thì xóa, tránh yêu cầu bị kẹt ở Pending
        logger.LogError(ex, "Không gửi được yêu cầu {Id} vào RabbitMQ", reservation.Id);
        db.Reservations.Remove(reservation);
        await db.SaveChangesAsync();
        return Results.Json(new { message = "Hàng đợi đang tạm ngừng, hãy thử lại sau" }, statusCode: 503);
    }

    logger.LogInformation("Đã gửi yêu cầu {Id} vào queue", reservation.Id);
    return Results.Accepted($"/reservations/{reservation.Id}", reservation);
});

app.MapGet("/reservations/{id:guid}", async (Guid id, LibraryDbContext db) =>
    await db.Reservations.FindAsync(id) is { } reservation
        ? Results.Ok(reservation)
        : Results.NotFound(new { message = "Không tìm thấy yêu cầu" }));

app.MapGet("/users/{userId:int}/reservations", async (int userId, LibraryDbContext db) =>
    await db.Users.FindAsync(userId) is null
        ? Results.NotFound(new { message = $"Không tìm thấy người dùng {userId}" })
        : Results.Ok(await db.Reservations.AsNoTracking()
            .Where(r => r.UserId == userId)
            .OrderByDescending(r => r.CreatedAt)
            .ToListAsync()));

app.MapLoanEndpoints();

app.Run();

// Chờ PostgreSQL sẵn sàng rồi tạo bảng và dữ liệu mẫu
static async Task InitDatabaseAsync(WebApplication app)
{
    for (var attempt = 1; ; attempt++)
    {
        try
        {
            using var scope = app.Services.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<LibraryDbContext>();
            await db.Database.EnsureCreatedAsync();
            return;
        }
        catch (Exception ex) when (attempt < 10)
        {
            app.Logger.LogWarning("Chưa kết nối được PostgreSQL (lần {Attempt}): {Error}", attempt, ex.Message);
            await Task.Delay(TimeSpan.FromSeconds(3));
        }
    }
}

public record CreateReservationRequest(int UserId, int BookId);
