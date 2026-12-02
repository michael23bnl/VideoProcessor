using RabbitMQ.Client;

namespace Shared.RabbitMq;

public interface IRabbitMqConnection
{
    IConnection Connection { get; }
    public Task<IChannel> CreateChannelAsync(
        CancellationToken cancellationToken = default);
}