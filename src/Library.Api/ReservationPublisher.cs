using System.Text.Json;
using Library.Shared;
using RabbitMQ.Client;

namespace Library.Api;

// Gửi yêu cầu đặt mượn vào queue reservation.requests
public sealed class ReservationPublisher(IConfiguration config) : IAsyncDisposable
{
    private readonly SemaphoreSlim _lock = new(1, 1);
    private IConnection? _connection;

    public async Task PublishAsync(ReservationRequested message, CancellationToken ct)
    {
        var connection = await GetConnectionAsync(ct);

        // Publisher confirm: chỉ coi là gửi xong khi RabbitMQ xác nhận đã nhận
        var options = new CreateChannelOptions(
            publisherConfirmationsEnabled: true,
            publisherConfirmationTrackingEnabled: true);
        await using var channel = await connection.CreateChannelAsync(options, ct);

        await channel.QueueDeclareAsync(Queues.ReservationRequests,
            durable: true, exclusive: false, autoDelete: false, cancellationToken: ct);

        await channel.BasicPublishAsync(
            exchange: "",
            routingKey: Queues.ReservationRequests,
            mandatory: true,
            basicProperties: new BasicProperties { Persistent = true },
            body: JsonSerializer.SerializeToUtf8Bytes(message),
            cancellationToken: ct);
    }

    private async Task<IConnection> GetConnectionAsync(CancellationToken ct)
    {
        await _lock.WaitAsync(ct);
        try
        {
            if (_connection is { IsOpen: true }) return _connection;
            if (_connection is not null) await _connection.DisposeAsync();
            _connection = null;

            var factory = new ConnectionFactory { HostName = config["RabbitMq:Host"] ?? "localhost" };
            _connection = await factory.CreateConnectionAsync(ct);
            return _connection;
        }
        finally
        {
            _lock.Release();
        }
    }

    public async ValueTask DisposeAsync()
    {
        if (_connection is not null) await _connection.DisposeAsync();
    }
}
