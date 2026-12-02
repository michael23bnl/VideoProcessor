using Microsoft.AspNetCore.Mvc;
using Shared.DTO;
using VideoDataMicroservice.Application.DTO;
using VideoDataMicroservice.Core.Abstractions;
using VideoDataMicroservice.Core.Enums;
using VideoDataMicroservice.Core.Models;

namespace VideoDataMicroservice.API.Controllers;

[ApiController]
[Route("[controller]")]
public class VideoDataController : ControllerBase
{
    private readonly IVideoDataService _videoDataService;

    public VideoDataController(IVideoDataService videoDataService)
    {
        _videoDataService = videoDataService;
    }

    [HttpPost("metadata")]
    public async Task<ActionResult<Guid>> CreateVideoMetadata(CreateVideoMetadataRequest request, CancellationToken cancellationToken)
    {
        var response = await _videoDataService.CreateVideoMetadataAsync(
            request.Id, 
            request.Title, 
            request.Description, 
            VideoStatus.Pending,
            null, 
            cancellationToken);

        if (response.IsFailure)
        {
            return BadRequest(response.Error);
        }

        return Ok(response.Value);
    }

    [HttpGet("{id}")]
    public async Task<ActionResult<VideoMetadata>> GetVideoData(Guid id, CancellationToken cancellationToken)
    {
        var response = await _videoDataService.GetVideoDataAsync(id, cancellationToken);

        if (response.IsFailure)
        {
            return NotFound(response.Error);
        }
        
        return Ok(response.Value);
    }

    // [HttpGet("get/all")]
    // public async Task<ActionResult<List<VideoMetadata>>> GetAllVideoData(CancellationToken cancellationToken)
    // {
    //     var response = await _videoDataService.GetAllVideoDataAsync(cancellationToken);
    //
    //     return Ok(response.Value);
    // }

    [HttpGet("uploads")]
    public async Task<ActionResult<List<UploadedVideoData>>> GetUploadedVideoData(CancellationToken cancellationToken)
    {
        var response = await _videoDataService.GetUploadedVideoDataAsync(cancellationToken);
        
        return Ok(response.Value);
    }
    
    [HttpPut("{id}/metadata")]
    public async Task<ActionResult<Guid>> UpdateVideoMetadata(Guid id, [FromBody] UpdateVideoMetadataRequest request, 
        CancellationToken cancellationToken)
    {
        var response = await _videoDataService
            .UpdateVideoMetadataAsync(id, request.Title, request.Description, request.ThumbnailUrl, cancellationToken);

        if (response.IsFailure)
        {
            return NotFound(response.Error);
        }
        
        return Ok(response.Value);
    }
    
    [HttpDelete("{id}")]
    public async Task<ActionResult<Guid>> DeleteVideoData(Guid id, CancellationToken cancellationToken)
    {
        var response = await _videoDataService.DeleteVideoDataAsync(id, cancellationToken);

        if (response.IsFailure)
        {
            return NotFound(response.Error);
        }
        
        return Ok(response.Value);
    }
}