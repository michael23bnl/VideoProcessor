using Amazon.S3;
using Amazon.S3.Model;
using VideoProcessingMicroservice.Application.Abstractions;

namespace VideoProcessingMicroservice.Infrastructure.S3;

public class S3VideoStorage : IVideoStorage
{
    private const int ChunkSize = 10 * 1024 * 1024;
    
    private readonly string _originalBucketName;
    private readonly string _processedBucketName;
    private readonly IAmazonS3 _s3Client;

    public S3VideoStorage(IAmazonS3 s3Client, IConfiguration config)
    {
        _s3Client = s3Client;
        _originalBucketName = config["Minio:Buckets:Original"];
        _processedBucketName = config["Minio:Buckets:Processed"];
    }

    public async Task<Stream> DownloadAsync(string key, CancellationToken cancellationToken)
    {
        var memoryStream = new MemoryStream();

        var request = new GetObjectRequest
        {
            BucketName = _originalBucketName,
            Key = key
        };

        using var response = await _s3Client.GetObjectAsync(request, cancellationToken);
        await response.ResponseStream.CopyToAsync(memoryStream, cancellationToken);

        memoryStream.Position = 0; // сброс позиции в начало
        return memoryStream;
    }
    
    public async Task<long> UploadAsync(Stream fileStream, string key, CancellationToken cancellationToken)
    {
        var initResponse = await _s3Client.InitiateMultipartUploadAsync(new InitiateMultipartUploadRequest
        {
            BucketName = _processedBucketName,
            Key = key
        }, cancellationToken);

        var uploadId = initResponse.UploadId;
        var partETags = new List<PartETag>();
        int partNumber = 1;

        var buffer = new byte[ChunkSize];
        int bytesRead;
        long totalBytes = 0;

        try
        {
            while ((bytesRead = await fileStream.ReadAsync(buffer, 0, buffer.Length, cancellationToken)) > 0)
            {
                using var memStream = new MemoryStream(buffer, 0, bytesRead);
                var uploadPartResponse = await _s3Client.UploadPartAsync(new UploadPartRequest
                {
                    BucketName = _processedBucketName,
                    Key = key,
                    UploadId = uploadId,
                    PartNumber = partNumber,
                    InputStream = memStream
                }, cancellationToken);

                partETags.Add(new PartETag(partNumber, uploadPartResponse.ETag));
                partNumber++;
                totalBytes += bytesRead;
            }

            await _s3Client.CompleteMultipartUploadAsync(new CompleteMultipartUploadRequest
            {
                BucketName = _processedBucketName,
                Key = key,
                UploadId = uploadId,
                PartETags = partETags
            }, cancellationToken);

            return totalBytes;
        }
        catch
        {
            await AbortUploadAsync(key, uploadId, cancellationToken);

            throw;
        }
    }
    
    private async Task AbortUploadAsync(string key, string uploadId, CancellationToken cancellationToken)
    {
        var abortRequest = new AbortMultipartUploadRequest
        {
            BucketName = _processedBucketName,
            Key = key,
            UploadId = uploadId
        };

        await _s3Client.AbortMultipartUploadAsync(abortRequest, cancellationToken);
    }
}
