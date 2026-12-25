using System.Text.Json;
using Library.Shared;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;

namespace Library.Worker;

// Nhận tin nhắn từ queue reservation.requests
public class ReservationConsumer(IServiceScopeFactory scopes, IConfiguration config,
    ILogger<ReservationConsumer> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await using var connection = await ConnectAsync(stoppingToken);
        await using var channel = await connection.CreateChannelAsync(cancellationToken: stoppingToken);

        await channel.QueueDeclareAsync(Queues.ReservationRequests,
            durable: true, exclusive: false, autoDelete: false, cancellationToken: stoppingToken);
        // Mỗi lần chỉ nhận 1 tin, xử lý xong mới nhận tiếp
        await channel.BasicQosAsync(0, 1, false, stoppingToken);

        var consumer = new AsyncEventingBasicConsumer(channel);
        consumer.ReceivedAsync += async (_, ea) =>
        {
            try
            {
                var message = JsonSerializer.Deserialize<ReservationRequested>(ea.Body.Span)
                    ?? throw new JsonException("Tin nhắn rỗng");

                using var scope = scopes.CreateScope();
                var processor = scope.ServiceProvider.GetRequiredService<ReservationProcessor>();
                await processor.ProcessAsync(message.ReservationId, stoppingToken);

                await channel.BasicAckAsync(ea.DeliveryTag, false, stoppingToken);
            }
            catch (JsonException ex)
            {
                logger.LogError(ex, "Tin nhắn sai định dạng, bỏ qua");
                await channel.BasicNackAsync(ea.DeliveryTag, false, requeue: false, stoppingToken);
            }
            catch (Exception ex) when (!stoppingToken.IsCancellationRequested)
            {
                logger.LogError(ex, "Lỗi xử lý, trả tin về queue sau 5 giây");
                await Task.Delay(TimeSpan.FromSeconds(5), stoppingToken);
                await channel.BasicNackAsync(ea.DeliveryTag, false, requeue: true, stoppingToken);
            }
        };

        await channel.BasicConsumeAsync(Queues.ReservationRequests,
            autoAck: false, consumer: consumer, cancellationToken: stoppingToken);
        logger.LogInformation("Worker đang chờ yêu cầu đặt mượn...");

        await Task.Delay(Timeout.Infinite, stoppingToken);
    }

    // Thử lại đến khi RabbitMQ sẵn sàng
    private async Task<IConnection> ConnectAsync(CancellationToken ct)
    {
        var factory = new ConnectionFactory { HostName = config["RabbitMq:Host"] ?? "localhost" };
        while (true)
        {
            try
            {
                return await factory.CreateConnectionAsync(ct);
            }
            catch (Exception ex) when (!ct.IsCancellationRequested)
            {
                logger.LogWarning("Chưa kết nối được RabbitMQ: {Error}", ex.Message);
                await Task.Delay(TimeSpan.FromSeconds(3), ct);
            }
        }
    }
}
