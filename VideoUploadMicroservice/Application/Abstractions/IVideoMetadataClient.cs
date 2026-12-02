using Shared.DTO;

namespace VideoUploadMicroservice.Application.Abstractions;

public interface IVideoMetadataClient
{
    Task CreateMetadataAsync(CreateVideoMetadataRequest request, CancellationToken cancellationToken);
}