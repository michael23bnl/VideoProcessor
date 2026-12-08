using System.Text;
using System.Text.Json;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;
using Shared.Events;
using VideoProcessingMicroservice.Application.Abstractions;

namespace VideoProcessingMicroservice.Infrastructure.RabbitMq;

public class RabbitMqSubscriber : IMessageSubscriber
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly IConfiguration _config;

    public RabbitMqSubscriber(IServiceScopeFactory scopeFactory, IConfiguration config)
    {
        _scopeFactory = scopeFactory;
        _config = config;
    }

    public async Task ReceiveMessageAsync(IChannel channel, CancellationToken cancellationToken)
    {
        var queue = await channel.QueueDeclareAsync(
            queue: "video-processing-queue",
            durable: true,
            autoDelete: false,
            exclusive: false,
            cancellationToken: cancellationToken);
        var prefetchCount = _config.GetValue<ushort>(
            "RabbitMQ:PrefetchCount");
        
        await channel.BasicQosAsync(
            prefetchSize: 0, 
            prefetchCount: prefetchCount, 
            global: false,
            cancellationToken: cancellationToken);
        
        var consumer = new AsyncEventingBasicConsumer(channel);

        consumer.ReceivedAsync += async (_, ea) =>
        {
            var body = ea.Body.ToArray();
            var messageJson = Encoding.UTF8.GetString(body);
            var message = JsonSerializer.Deserialize<VideoUploadedEvent>(messageJson);
            
            using var scope = _scopeFactory.CreateScope();
            var handler = scope.ServiceProvider.GetRequiredService<IVideoUploadedHandler>();
            
            await handler.HandleAsync(message, cancellationToken);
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