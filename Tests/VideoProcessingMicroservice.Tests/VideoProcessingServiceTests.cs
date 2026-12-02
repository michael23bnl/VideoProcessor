using System.Text;
using Moq;
using Shared.DTO;
using Shared.Enums;
using VideoProcessingMicroservice.Application.Abstractions;
using VideoProcessingMicroservice.Application.Services;
using VideoProcessingMicroservice.Core;
using Xunit;

namespace Tests.VideoProcessingMicroservice.Tests;

public class VideoProcessingServiceTests
{
    private readonly Mock<IVideoStorage> _storageMock;
    private readonly Mock<IVideoProcessor> _processorMock;
    private readonly Mock<IVideoMetadataClient> _metadataClientMock;
    private readonly VideoProcessingService _service;

    public VideoProcessingServiceTests()
    {
        _storageMock = new Mock<IVideoStorage>();
        _processorMock = new Mock<IVideoProcessor>();
        _metadataClientMock = new Mock<IVideoMetadataClient>();

        _service = new VideoProcessingService(
            _storageMock.Object,
            _processorMock.Object,
            _metadataClientMock.Object);
    }

    [Fact]
    public async Task ProcessVideoAsync_Hls_ShouldSetReady()
    {
        var id = Guid.NewGuid();
        var key = $"{Guid.NewGuid()}.mp4";

        _storageMock
            .Setup(x => x.DownloadAsync(key, CancellationToken.None))
            .ReturnsAsync(new MemoryStream(Encoding.UTF8.GetBytes("video")));

        _processorMock
            .Setup(x => x.ProcessAsync(
                It.IsAny<Stream>(),
                It.IsAny<string>(),
                It.IsAny<string>(),
                AdaptiveFormat.Hls,
                CancellationToken.None))
            .Returns(Task.CompletedTask);

        _metadataClientMock
            .Setup(x => x.CreateManifestAsync(
                It.IsAny<CreateVideoManifestRequest>(),
                CancellationToken.None))
            .Returns(Task.CompletedTask);

        _metadataClientMock
            .Setup(x => x.UpdateStatusAsync(
                It.IsAny<UpdateVideoStatusRequest>(),
                CancellationToken.None))
            .Returns(Task.CompletedTask);

        await _service.ProcessVideoAsync(
            key,
            id,
            AdaptiveFormat.Hls,
            CancellationToken.None);

        _processorMock.Verify(x => x.ProcessAsync(
            It.IsAny<Stream>(),
            It.IsAny<string>(),
            It.IsAny<string>(),
            AdaptiveFormat.Hls,
            CancellationToken.None), Times.Once);

        _metadataClientMock.Verify(x => x.UpdateStatusAsync(
            It.Is<UpdateVideoStatusRequest>(r =>
                r.Id == id &&
                r.Status == VideoStatus.Ready),
            CancellationToken.None), Times.Once);
    }

    [Fact]
    public async Task ProcessVideoAsync_Dash_ShouldSetReady()
    {
        var id = Guid.NewGuid();
        var key = $"{Guid.NewGuid()}.mp4";

        _storageMock
            .Setup(x => x.DownloadAsync(key, CancellationToken.None))
            .ReturnsAsync(new MemoryStream());

        _processorMock
            .Setup(x => x.ProcessAsync(
                It.IsAny<Stream>(),
                It.IsAny<string>(),
                It.IsAny<string>(),
                AdaptiveFormat.Dash,
                CancellationToken.None))
            .Returns(Task.CompletedTask);

        await _service.ProcessVideoAsync(
            key,
            id,
            AdaptiveFormat.Dash,
            CancellationToken.None);

        _processorMock.Verify(x => x.ProcessAsync(
            It.IsAny<Stream>(),
            It.IsAny<string>(),
            It.IsAny<string>(),
            AdaptiveFormat.Dash,
            CancellationToken.None), Times.Once);

        _metadataClientMock.Verify(x => x.UpdateStatusAsync(
            It.Is<UpdateVideoStatusRequest>(r =>
                r.Id == id &&
                r.Status == VideoStatus.Ready),
            CancellationToken.None), Times.Once);
    }

    [Fact]
    public async Task ProcessVideoAsync_WhenProcessingFails_ShouldSetFailed()
    {
        var id = Guid.NewGuid();
        var key = $"{Guid.NewGuid()}.mp4";

        _storageMock
            .Setup(x => x.DownloadAsync(key, CancellationToken.None))
            .ThrowsAsync(new Exception());

        _metadataClientMock
            .Setup(x => x.UpdateStatusAsync(
                It.IsAny<UpdateVideoStatusRequest>(),
                CancellationToken.None))
            .Returns(Task.CompletedTask);

        await _service.ProcessVideoAsync(
            key,
            id,
            AdaptiveFormat.Hls,
            CancellationToken.None);

        _metadataClientMock.Verify(x => x.UpdateStatusAsync(
            It.Is<UpdateVideoStatusRequest>(r =>
                r.Id == id &&
                r.Status == VideoStatus.Failed),
            CancellationToken.None), Times.Once);
    }
}