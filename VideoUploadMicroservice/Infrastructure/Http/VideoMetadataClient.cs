using Shared.DTO;
using VideoUploadMicroservice.Application.Abstractions;

namespace VideoUploadMicroservice.Infrastructure.Http;

public class VideoMetadataClient : IVideoMetadataClient
{
    private readonly HttpClient _httpClient;

    public VideoMetadataClient(HttpClient httpClient)
    {
        _httpClient = httpClient;
    }

    public async Task CreateMetadataAsync(CreateVideoMetadataRequest request, CancellationToken cancellationToken)
    {
        var response = await _httpClient.PostAsJsonAsync("/videodata/metadata", request, cancellationToken);
        
        response.EnsureSuccessStatusCode();
    }
}