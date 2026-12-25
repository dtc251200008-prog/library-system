using Library.Shared;
using Microsoft.EntityFrameworkCore;

namespace Library.Api;

public static class LoanEndpoints
{
    public static void MapLoanEndpoints(this IEndpointRouteBuilder app)
    {
        // Reserved -> Borrowed (bản sách đã được trừ từ lúc Reserved)
        app.MapPut("/reservations/{id:guid}/borrow", (Guid id, LibraryDbContext db) =>
            ChangeStatusAsync(db, id, ReservationStatus.Reserved, ReservationStatus.Borrowed));

        // Borrowed -> Returned (cộng lại 1 bản)
        app.MapPut("/reservations/{id:guid}/return", (Guid id, LibraryDbContext db) =>
            ChangeStatusAsync(db, id, ReservationStatus.Borrowed, ReservationStatus.Returned));
    }

    private static async Task<IResult> ChangeStatusAsync(LibraryDbContext db, Guid id,
        ReservationStatus from, ReservationStatus to)
    {
        await using var tx = await db.Database.BeginTransactionAsync();

        // UPDATE có điều kiện: gọi trùng hai lần thì chỉ một lần thành công
        var changed = await db.Reservations
            .Where(r => r.Id == id && r.Status == from)
            .ExecuteUpdateAsync(s => s
                .SetProperty(r => r.Status, to)
                .SetProperty(r => r.UpdatedAt, DateTime.UtcNow));

        var reservation = await db.Reservations.AsNoTracking().SingleOrDefaultAsync(r => r.Id == id);
        if (reservation is null)
            return Results.NotFound(new { message = "Không tìm thấy yêu cầu" });
        if (changed == 0)
            return Results.Conflict(new { message = $"Yêu cầu đang ở trạng thái {reservation.Status}, cần {from} mới chuyển được sang {to}" });

        if (to == ReservationStatus.Returned)
            await db.Books.Where(b => b.Id == reservation.BookId)
                .ExecuteUpdateAsync(s => s.SetProperty(b => b.AvailableCopies, b => b.AvailableCopies + 1));

        await tx.CommitAsync();
        return Results.Ok(reservation);
    }
}
