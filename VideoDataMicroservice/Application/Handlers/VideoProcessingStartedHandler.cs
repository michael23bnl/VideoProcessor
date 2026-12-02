using Shared.Events;
using VideoDataMicroservice.Application.Abstractions;
using VideoDataMicroservice.Core.Abstractions;
using VideoDataMicroservice.Core.Enums;

namespace VideoDataMicroservice.Application.Handlers;

public class VideoProcessingStartedHandler : IVideoProcessingStartedHandler
{
    private readonly IVideoDataService _videoDataService;

    public VideoProcessingStartedHandler(IVideoDataService videoDataService)
    {
        _videoDataService = videoDataService;
    }

    public async Task HandleAsync(VideoProcessingStartedEvent message, CancellationToken cancellationToken)
    {
        await _videoDataService.UpdateVideoStatusAsync(message.Id, VideoStatus.Processing, cancellationToken);
    }
}