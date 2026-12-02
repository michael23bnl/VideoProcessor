

using Shared.DTO;
using Shared.Events;
using VideoUploadMicroservice.Application.Abstractions;
using VideoUploadMicroservice.Application.DTO.PresignedURL;
using VideoUploadMicroservice.Core.Abstractions;

namespace VideoUploadMicroservice.Application.Services;

public class VideoUploadService : IVideoUploadService
{
    private readonly IVideoStorage _videoStorage;
    private readonly IVideoMetadataClient _videoMetadataClient;
    private readonly IMessageProducer _messageProducer;
    private readonly ILogger<VideoUploadService> _logger;

    public VideoUploadService(IVideoStorage videoStorage, IVideoMetadataClient videoMetadataClient,
        IMessageProducer messageProducer, ILogger<VideoUploadService> logger)
    {
        _videoStorage = videoStorage;
        _videoMetadataClient = videoMetadataClient;
        _messageProducer = messageProducer;
        _logger = logger;
    }

    public async Task<InitiateResponse> InitiateUploadAsync(UploadRequest request, CancellationToken cancellationToken)
    {
        var videoId = Guid.NewGuid();
        
        _logger.LogInformation(
            "Initiating video upload. VideoId: {VideoId}, FileSize: {FileSize} bytes",
            videoId, request.FileSize);
        
        var storageResponse = await _videoStorage.InitiateUploadAsync(request, videoId, cancellationToken);
        
        _logger.LogInformation("Upload initiated. VideoId: {VideoId}", videoId);
        
        await _videoMetadataClient.CreateMetadataAsync(new CreateVideoMetadataRequest
        (
            videoId,
            request.Title,
            request.Description
        ), cancellationToken);
        
        return storageResponse;
    }

    public async Task<UploadCompletedResponse> CompleteUploadAsync(CompleteUploadRequest request,
        CancellationToken cancellationToken)
    {
        var storageResponse = await _videoStorage.CompleteUploadAsync(request, cancellationToken);
        
        var videoUploadedEvent = new VideoUploadedEvent(
            storageResponse.Key,
            request.VideoId
        );
        
        await _messageProducer.SendMessageAsync(videoUploadedEvent, cancellationToken);

        return storageResponse;
    }

    public async Task<string> GetDownloadUrlAsync(string key)
    {
        var url = await _videoStorage.GetDownloadUrlAsync(key);

        return url;
    }
}