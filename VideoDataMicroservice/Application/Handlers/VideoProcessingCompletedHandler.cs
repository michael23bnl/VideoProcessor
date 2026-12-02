using Shared.Events;
using VideoDataMicroservice.Application.Abstractions;
using VideoDataMicroservice.Core.Abstractions;
using VideoDataMicroservice.Core.Enums;

namespace VideoDataMicroservice.Application.Handlers;

public class VideoProcessingCompletedHandler : IVideoProcessingCompletedHandler
{
    private readonly IVideoDataService _videoDataService;

    public VideoProcessingCompletedHandler(IVideoDataService videoDataService)
    {
        _videoDataService = videoDataService;
    }

    public async Task HandleAsync(VideoProcessingCompletedEvent message, CancellationToken cancellationToken)
    {
        await _videoDataService.CreateVideoManifestAsync(
            message.Id, 
            message.Format, 
            message.S3Key, 
            cancellationToken);
        
        await _videoDataService.UpdateVideoStatusAsync(message.Id, VideoStatus.Ready, cancellationToken);
    }
}