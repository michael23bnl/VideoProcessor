using System.Linq.Expressions;
using Moq;
using Shared.Enums;
using VideoDataMicroservice.Application.Services;
using VideoDataMicroservice.Core.Abstractions;
using VideoDataMicroservice.Core.Models;
using VideoDataMicroservice.Core.Models.Errors;
using Xunit;

namespace Tests.VideoDataMicroservice.Tests;

public class VideoDataServiceTests
{
    private readonly Mock<IVideoDataRepository> _repositoryMock;
    private readonly VideoDataService _service;

    public VideoDataServiceTests()
    {
        _repositoryMock = new Mock<IVideoDataRepository>();
        _service = new VideoDataService(_repositoryMock.Object);
    }

    [Fact]
    public async Task CreateVideoMetadataAsync_ShouldReturnId()
    {
        var id = Guid.NewGuid();

        _repositoryMock
            .Setup(x => x.CreateMetadataAsync(
                id,
                "Test video",
                "Description",
                VideoStatus.Processing,
                null,
                CancellationToken.None))
            .ReturnsAsync(id);

        var result = await _service.CreateVideoMetadataAsync(
            id,
            "Test video",
            "Description",
            VideoStatus.Processing,
            null,
            CancellationToken.None);

        Xunit.Assert.True(result.IsSuccess);
        Xunit.Assert.Equal(id, result.Value);
    }

    [Fact]
    public async Task CreateVideoMetadataAsync_WithEmptyTitle_ShouldReturnError()
    {
        var result = await _service.CreateVideoMetadataAsync(
            Guid.NewGuid(),
            "",
            null,
            VideoStatus.Processing,
            null,
            CancellationToken.None);

        Xunit.Assert.False(result.IsSuccess);
        Xunit.Assert.Equal(VideoDataError.InvalidTitle, result.Error);
    }

    [Fact]
    public async Task CreateVideoManifestAsync_ShouldReturnId()
    {
        var id = Guid.NewGuid();

        _repositoryMock
            .Setup(x => x.CreateManifestAsync(
                id,
                "HLS",
                "video/manifest.m3u8",
                CancellationToken.None))
            .ReturnsAsync(Guid.NewGuid());

        _repositoryMock
            .Setup(x => x.SetUploadDateAsync(id, CancellationToken.None))
            .ReturnsAsync(1);

        var result = await _service.CreateVideoManifestAsync(
            id,
            "HLS",
            "video/manifest.m3u8",
            CancellationToken.None);

        Xunit.Assert.True(result.IsSuccess);
        Xunit.Assert.Equal(id, result.Value);
    }

    [Fact]
    public async Task GetVideoDataAsync_ShouldReturnVideo()
    {
        var id = Guid.NewGuid();

        var video = new VideoMetadata
        {
            Id = id,
            Title = "Test video",
            Status = VideoStatus.Ready
        };

        _repositoryMock
            .Setup(x => x.GetAsync(id, CancellationToken.None))
            .ReturnsAsync(video);

        var result = await _service.GetVideoDataAsync(
            id,
            CancellationToken.None);

        Xunit.Assert.True(result.IsSuccess);
        Xunit.Assert.Equal(id, result.Value.Id);
        Xunit.Assert.Equal("Test video", result.Value.Title);
    }

    [Fact]
    public async Task GetVideoDataAsync_WhenVideoNotFound_ShouldReturnError()
    {
        var id = Guid.NewGuid();

        _repositoryMock
            .Setup(x => x.GetAsync(id, CancellationToken.None))
            .ReturnsAsync((VideoMetadata?)null);

        var result = await _service.GetVideoDataAsync(
            id,
            CancellationToken.None);

        Xunit.Assert.False(result.IsSuccess);
        Xunit.Assert.Equal(VideoDataError.NotFound, result.Error);
    }

    [Fact]
    public async Task GetUploadedVideoDataAsync_ShouldReturnReadyVideos()
    {
        var id = Guid.NewGuid();
        var uploadedAt = DateTime.UtcNow;

        var video = new VideoMetadata
        {
            Id = id,
            Title = "Test video",
            Description = "Description",
            Status = VideoStatus.Ready,
            UploadedAt = uploadedAt
        };

        video.Manifests =
        [
            new VideoManifest
            {
                Id = Guid.NewGuid(),
                VideoId = id,
                Protocol = "HLS",
                S3Key = "video/manifest.m3u8",
                Metadata = video
            }
        ];

        _repositoryMock
            .Setup(x => x.GetAllFilteredAsync(
                It.IsAny<Expression<Func<VideoMetadata, bool>>>(),
                CancellationToken.None))
            .ReturnsAsync([video]);

        var result = await _service.GetUploadedVideoDataAsync(
            CancellationToken.None);

        Xunit.Assert.True(result.IsSuccess);
        Xunit.Assert.Single(result.Value);
        Xunit.Assert.Equal(id, result.Value[0].Id);
        Xunit.Assert.Equal("Test video", result.Value[0].Title);
        Xunit.Assert.Single(result.Value[0].Manifests);
    }

    [Fact]
    public async Task UpdateVideoStatusAsync_ShouldReturnId()
    {
        var id = Guid.NewGuid();

        _repositoryMock
            .Setup(x => x.UpdateStatusAsync(
                id,
                VideoStatus.Ready,
                CancellationToken.None))
            .ReturnsAsync(1);

        var result = await _service.UpdateVideoStatusAsync(
            id,
            VideoStatus.Ready,
            CancellationToken.None);

        Xunit.Assert.True(result.IsSuccess);
        Xunit.Assert.Equal(id, result.Value);
    }

    [Fact]
    public async Task DeleteVideoDataAsync_ShouldReturnId()
    {
        var id = Guid.NewGuid();

        _repositoryMock
            .Setup(x => x.DeleteAsync(id, CancellationToken.None))
            .ReturnsAsync(1);

        var result = await _service.DeleteVideoDataAsync(
            id,
            CancellationToken.None);

        Xunit.Assert.True(result.IsSuccess);
        Xunit.Assert.Equal(id, result.Value);
    }
}