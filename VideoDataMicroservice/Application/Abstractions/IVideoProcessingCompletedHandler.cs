using Shared.Events;

namespace VideoDataMicroservice.Application.Abstractions;

public interface IVideoProcessingCompletedHandler
{
    Task HandleAsync(VideoProcessingCompletedEvent message, CancellationToken cancellationToken);
}