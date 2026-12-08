using Amazon.Runtime;
using Amazon.S3;

namespace VideoUploadMicroservice.Infrastructure.S3;

public class S3Clients : IDisposable
{
    public IAmazonS3 Internal { get; }
    public IAmazonS3 External { get; }

    public S3Clients(IConfiguration config)
    {
        var credentials = new BasicAWSCredentials(
            config["Minio:AccessKey"],
            config["Minio:SecretKey"]);
        
        Internal = CreateClient(credentials, config["Minio:InternalEndpoint"]);
        External = CreateClient(credentials, config["Minio:ExternalEndpoint"]);
    }

    private static IAmazonS3 CreateClient(AWSCredentials credentials, string endpoint)
    {
        var s3Config = new AmazonS3Config
        {
            ServiceURL = endpoint,
            ForcePathStyle = true,
            UseHttp = true
        };
        
        return new AmazonS3Client(credentials, s3Config);
    }

    public void Dispose()
    {
        Internal.Dispose();
        External.Dispose();
    }
}