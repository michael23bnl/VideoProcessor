
using System.Text;
using System.Text.Json;
using RabbitMQ.Client;
using Shared.Events;
using Shared.RabbitMq;
using VideoProcessingMicroservice.Application.Abstractions;

namespace VideoProcessingMicroservice.Infrastructure.RabbitMq;

public class RabbitMqProducer : IMessageProducer
{
    private readonly IChannel _channel;

    private RabbitMqProducer(IChannel channel)
    {
        _channel = channel;
    }

    public static async Task<RabbitMqProducer> CreateAsync(
        IRabbitMqConnection connection,
        CancellationToken cancellationToken)
    {
        var channel = await connection.CreateChannelAsync(cancellationToken);

        await channel.ExchangeDeclareAsync(
            exchange: "video.events",
            type: ExchangeType.Topic,
            durable: true,
            cancellationToken: cancellationToken);

        return new RabbitMqProducer(channel);
    }

    public async Task SendMessageAsync(
        VideoProcessingStartedEvent message,
        CancellationToken cancellationToken)
    {
        await PublishAsync(
            message,
            "video.processing.started",
            cancellationToken);
    }

    public async Task SendMessageAsync(
        VideoProcessingCompletedEvent message,
        CancellationToken cancellationToken)
    {
        await PublishAsync(
            message,
            "video.processing.completed",
            cancellationToken);
    }

    public async Task SendMessageAsync(
        VideoProcessingFailedEvent message,
        CancellationToken cancellationToken)
    {
        await PublishAsync(
            message,
            "video.processing.failed",
            cancellationToken);
    }

    private async Task PublishAsync<T>(
        T message,
        string routingKey,
        CancellationToken cancellationToken)
    {
        var messageJson = JsonSerializer.Serialize(message);
        var body = Encoding.UTF8.GetBytes(messageJson);

        var properties = new BasicProperties
        {
            Persistent = true
        };

        await _channel.BasicPublishAsync(
            exchange: "video.events",
            routingKey: routingKey,
            mandatory: true,
            basicProperties: properties,
            body: body,
            cancellationToken: cancellationToken);
    }
}
