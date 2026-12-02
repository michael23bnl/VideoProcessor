using System.Text.Json;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;
using VideoDataMicroservice.Application.Abstractions;
using Shared.Events;

namespace VideoDataMicroservice.Infrastructure.RabbitMq;

public class RabbitMqSubscriber : IMessageSubscriber
{
    private readonly IServiceScopeFactory _scopeFactory;

    public RabbitMqSubscriber(IServiceScopeFactory scopeFactory)
    {
        _scopeFactory = scopeFactory;
    }

    public async Task ReceiveMessageAsync(
        IChannel channel,
        CancellationToken cancellationToken)
    {
        const string exchange = "video.events";
        const string queueName = "metadata.events";

        await channel.ExchangeDeclareAsync(
            exchange: exchange,
            type: ExchangeType.Topic,
            durable: true,
            cancellationToken: cancellationToken);

        var queue = await channel.QueueDeclareAsync(
            queue: queueName,
            durable: true,
            autoDelete: false,
            exclusive: false,
            cancellationToken: cancellationToken);

        await channel.QueueBindAsync(
            queue: queue.QueueName,
            exchange: exchange,
            routingKey: "video.processing.*",
            cancellationToken: cancellationToken);

        await channel.BasicQosAsync(
            prefetchSize: 0,
            prefetchCount: 1,
            global: false,
            cancellationToken: cancellationToken);

        var consumer = new AsyncEventingBasicConsumer(channel);

        consumer.ReceivedAsync += async (_, ea) =>
        {
            var body = ea.Body.ToArray();
            var messageJson = System.Text.Encoding.UTF8.GetString(body);

            using var scope = _scopeFactory.CreateScope();

            switch (ea.RoutingKey)
            {
                case "video.processing.started":
                {
                    var message = JsonSerializer.Deserialize<VideoProcessingStartedEvent>(
                        messageJson);

                    var handler = scope.ServiceProvider
                        .GetRequiredService<IVideoProcessingStartedHandler>();

                    await handler.HandleAsync(message, cancellationToken);
                    break;
                }

                case "video.processing.completed":
                {
                    var message = JsonSerializer.Deserialize<VideoProcessingCompletedEvent>(
                        messageJson);

                    var handler = scope.ServiceProvider
                        .GetRequiredService<IVideoProcessingCompletedHandler>();

                    await handler.HandleAsync(message, cancellationToken);
                    break;
                }

                case "video.processing.failed":
                {
                    var message = JsonSerializer.Deserialize<VideoProcessingFailedEvent>(
                        messageJson);

                    var handler = scope.ServiceProvider
                        .GetRequiredService<IVideoProcessingFailedHandler>();

                    await handler.HandleAsync(message, cancellationToken);
                    break;
                }
            }

            await channel.BasicAckAsync(
                deliveryTag: ea.DeliveryTag,
                multiple: false,
                cancellationToken: cancellationToken);
        };

        await channel.BasicConsumeAsync(
            queue: queue.QueueName,
            autoAck: false,
            consumer: consumer,
            cancellationToken: cancellationToken);
    }
}