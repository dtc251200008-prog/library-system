using Library.Shared;
using Microsoft.EntityFrameworkCore;

namespace Library.Worker;

// Nghiệp vụ: chuyển yêu cầu Pending thành Reserved hoặc Rejected
public class ReservationProcessor(LibraryDbContext db, ILogger<ReservationProcessor> logger)
{
    public async Task ProcessAsync(Guid id, CancellationToken ct)
    {
        await using var tx = await db.Database.BeginTransactionAsync(ct);

        // "Giành" yêu cầu: khóa dòng, chỉ tiếp tục nếu còn Pending
        var claimed = await db.Reservations
            .Where(r => r.Id == id && r.Status == ReservationStatus.Pending)
            .ExecuteUpdateAsync(s => s.SetProperty(r => r.UpdatedAt, DateTime.UtcNow), ct);
        if (claimed == 0)
        {
            logger.LogWarning("Bỏ qua {Id}: không tồn tại hoặc đã xử lý", id);
            return;
        }

        var reservation = await db.Reservations.SingleAsync(r => r.Id == id, ct);

        // Trừ 1 bản chỉ khi còn bản: hai worker không thể cùng lấy bản cuối
        var taken = await db.Books
            .Where(b => b.Id == reservation.BookId && b.AvailableCopies > 0)
            .ExecuteUpdateAsync(s => s.SetProperty(b => b.AvailableCopies, b => b.AvailableCopies - 1), ct);

        reservation.Status = taken == 1 ? ReservationStatus.Reserved : ReservationStatus.Rejected;
        reservation.Reason = taken == 1 ? null : "Sách đã hết bản khả dụng";

        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
        logger.LogInformation("Yêu cầu {Id} -> {Status}", id, reservation.Status);
    }
}
