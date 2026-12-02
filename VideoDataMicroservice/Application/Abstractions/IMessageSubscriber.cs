using RabbitMQ.Client;

namespace VideoDataMicroservice.Application.Abstractions;

public interface IMessageSubscriber
{
    Task ReceiveMessageAsync(IChannel channel, CancellationToken cancellationToken);
}