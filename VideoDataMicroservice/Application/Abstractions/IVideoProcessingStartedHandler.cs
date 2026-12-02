using Shared.Events;

namespace VideoDataMicroservice.Application.Abstractions;

public interface IVideoProcessingStartedHandler
{
    Task HandleAsync(VideoProcessingStartedEvent message, CancellationToken cancellationToken);
}