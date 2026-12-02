using Shared.Events;

namespace VideoProcessingMicroservice.Application.Abstractions;

public interface IMessageProducer
{
    Task SendMessageAsync(
        VideoProcessingStartedEvent message,
        CancellationToken cancellationToken);

    Task SendMessageAsync(
        VideoProcessingCompletedEvent message,
        CancellationToken cancellationToken);

    Task SendMessageAsync(
        VideoProcessingFailedEvent message,
        CancellationToken cancellationToken);
}