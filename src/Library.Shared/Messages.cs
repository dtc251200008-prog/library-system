namespace Library.Shared;

public static class Queues
{
    public const string ReservationRequests = "reservation.requests";
}

/// <summary>Tin nhắn gửi qua RabbitMQ: chỉ mang Id, worker tự đọc dữ liệu từ DB.</summary>
public record ReservationRequested(Guid ReservationId);
