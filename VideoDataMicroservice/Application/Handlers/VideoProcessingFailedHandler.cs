using Shared.Events;
using VideoDataMicroservice.Application.Abstractions;
using VideoDataMicroservice.Core.Abstractions;
using VideoDataMicroservice.Core.Enums;

namespace VideoDataMicroservice.Application.Handlers;

public class VideoProcessingFailedHandler : IVideoProcessingFailedHandler
{
    private readonly IVideoDataService _videoDataService;

    public VideoProcessingFailedHandler(IVideoDataService videoDataService)
    {
        _videoDataService = videoDataService;
    }

    public async Task HandleAsync(VideoProcessingFailedEvent message, CancellationToken cancellationToken)
    {
        await _videoDataService.UpdateVideoStatusAsync(message.Id, VideoStatus.Failed, cancellationToken);
    }
}