using Shared.Events;

namespace VideoProcessingMicroservice.Application.Abstractions;

public interface IVideoUploadedHandler
{
    Task HandleAsync(VideoUploadedEvent message, CancellationToken cancellationToken);
}