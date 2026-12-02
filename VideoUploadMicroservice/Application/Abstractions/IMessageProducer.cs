
using Shared.Events;

namespace VideoUploadMicroservice.Application.Abstractions;

public interface IMessageProducer
{
    Task SendMessageAsync(VideoUploadedEvent message, CancellationToken ct);
}