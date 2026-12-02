
namespace VideoProcessingMicroservice.Application.Abstractions;

public interface IVideoStorage
{
    public Task<Stream> DownloadAsync(string key, CancellationToken cancellationToken);
    public Task<long> UploadAsync(Stream fileStream, string key, CancellationToken cancellationToken);
}