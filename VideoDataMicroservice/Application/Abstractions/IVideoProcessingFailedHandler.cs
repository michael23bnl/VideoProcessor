using Shared.Events;

namespace VideoDataMicroservice.Application.Abstractions;

public interface IVideoProcessingFailedHandler
{
    Task HandleAsync(VideoProcessingFailedEvent message, CancellationToken cancellationToken);
}