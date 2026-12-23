using Microsoft.EntityFrameworkCore;

namespace Library.Shared;

// Đặt ở Shared để API và Worker dùng chung
public class LibraryDbContext(DbContextOptions<LibraryDbContext> options) : DbContext(options)
{
    public DbSet<Book> Books => Set<Book>();
    public DbSet<User> Users => Set<User>();
    public DbSet<Reservation> Reservations => Set<Reservation>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        // Lưu trạng thái dạng chữ cho dễ đọc trong CSDL
        modelBuilder.Entity<Reservation>().Property(r => r.Status).HasConversion<string>();

        // Dữ liệu mẫu
        modelBuilder.Entity<Book>().HasData(
            new Book { Id = 1, Title = "Lập trình C# căn bản", Author = "Nguyễn Văn A", TotalCopies = 5, AvailableCopies = 5 },
            new Book { Id = 2, Title = "Hệ thống phân tán", Author = "Trần Thị B", TotalCopies = 3, AvailableCopies = 3 },
            new Book { Id = 3, Title = "RabbitMQ thực hành", Author = "Lê Văn C", TotalCopies = 1, AvailableCopies = 1 });

        modelBuilder.Entity<User>().HasData(
            new User { Id = 1, FullName = "Người dùng 1", Email = "user1@example.com" },
            new User { Id = 2, FullName = "Người dùng 2", Email = "user2@example.com" });
    }
}
