using Library.Shared;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddDbContext<LibraryDbContext>(o =>
    o.UseNpgsql(builder.Configuration.GetConnectionString("Default")));

var app = builder.Build();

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
