
using VideoUploadMicroservice.Application.DTO.PresignedURL;

namespace VideoUploadMicroservice.Application.Abstractions;

public interface IVideoStorage
{
    Task<InitiateResponse> InitiateUploadAsync(UploadRequest request, Guid videoId, CancellationToken cancellationToken);
    Task<UploadCompletedResponse> CompleteUploadAsync(CompleteUploadRequest request, CancellationToken cancellationToken);
    Task<string> GetDownloadUrlAsync(string key);
}