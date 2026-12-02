
using Moq;
using Shared.DTO;
using Shared.Enums;
using VideoUploadMicroservice.Application.Abstractions;
using VideoUploadMicroservice.Application.DTO;
using VideoUploadMicroservice.Application.DTO.PresignedURL;
using VideoUploadMicroservice.Application.Services;
using Xunit;

namespace Tests.VideoUploadMicroservice.Tests;

public class VideoUploadServiceTests
{
    private readonly Mock<IVideoStorage> _videoStorageMock;
    private readonly Mock<IVideoMetadataClient> _videoMetadataClientMock;
    private readonly Mock<IMessageProducer> _messageProducerMock;

    private readonly VideoUploadService _service;

    public VideoUploadServiceTests()
    {
        _videoStorageMock = new Mock<IVideoStorage>();
        _videoMetadataClientMock = new Mock<IVideoMetadataClient>();
        _messageProducerMock = new Mock<IMessageProducer>();

        _service = new VideoUploadService(
            _videoStorageMock.Object,
            _videoMetadataClientMock.Object,
            _messageProducerMock.Object);
    }

    
    [Fact]
    public async Task InitiateUploadAsync_ShouldInitiateUploadAndCreateMetadata()
    {
        var request = new UploadRequest(
            "video.mp4",
            1024 * 1024,
            "Test video",
            "Test description");

        var expectedResponse = new InitiateResponse(
            "upload-123",
            "video-original/video.mp4",
            [],
            Guid.NewGuid());

        _videoStorageMock
            .Setup(x => x.InitiateUploadAsync(
                request,
                It.IsAny<Guid>(),
                CancellationToken.None))
            .ReturnsAsync(expectedResponse);

        var result = await _service.InitiateUploadAsync(
            request,
            CancellationToken.None);

        Xunit.Assert.Equal(expectedResponse, result);

        _videoStorageMock.Verify(
            x => x.InitiateUploadAsync(
                request,
                It.IsAny<Guid>(),
                CancellationToken.None),
            Times.Once);

        _videoMetadataClientMock.Verify(
            x => x.CreateMetadataAsync(
                It.Is<CreateVideoMetadataRequest>(metadata =>
                    metadata.Title == request.Title &&
                    metadata.Description == request.Description),
                CancellationToken.None),
            Times.Once);
    }

    [Fact]
    public async Task CompleteUploadAsync_ShouldCompleteUploadUpdateStatusAndSendEvent()
    {
        var videoId = Guid.NewGuid();

        var request = new CompleteUploadRequest(
            "upload-123",
            "video-original/video.mp4",
            [],
            videoId);

        var expectedResponse = new UploadCompletedResponse(
            "video-original/video.mp4");

        _videoStorageMock
            .Setup(x => x.CompleteUploadAsync(
                request,
                CancellationToken.None))
            .ReturnsAsync(expectedResponse);

        var result = await _service.CompleteUploadAsync(
            request,
            CancellationToken.None);

        Xunit.Assert.Equal(expectedResponse, result);

        _videoStorageMock.Verify(
            x => x.CompleteUploadAsync(
                request,
                CancellationToken.None),
            Times.Once);

        _videoMetadataClientMock.Verify(
            x => x.UpdateStatusAsync(
                It.Is<UpdateVideoStatusRequest>(status =>
                    status.Id == videoId &&
                    status.Status == VideoStatus.Processing),
                CancellationToken.None),
            Times.Once);

        _messageProducerMock.Verify(
            x => x.SendMessageAsync(
                It.Is<VideoUploadedEvent>(message =>
                    message.Key == expectedResponse.Key &&
                    message.Id == videoId),
                CancellationToken.None),
            Times.Once);
    }

    [Fact]
    public async Task GetDownloadUrlAsync_ShouldReturnUrlFromStorage()
    {
        const string key = "video-processed/video.m3u8";
        const string expectedUrl =
            "https://storage.example.com/video-processed/video.m3u8";

        _videoStorageMock
            .Setup(x => x.GetDownloadUrlAsync(key))
            .ReturnsAsync(expectedUrl);

        var result = await _service.GetDownloadUrlAsync(key);

        Xunit.Assert.Equal(expectedUrl, result);

        _videoStorageMock.Verify(
            x => x.GetDownloadUrlAsync(key),
            Times.Once);
    }
}

