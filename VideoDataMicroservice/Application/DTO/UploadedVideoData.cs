namespace VideoDataMicroservice.Application.DTO;

public record UploadedVideoData(Guid Id, List<VideoManifestInfo> Manifests, string Title, string? Description, 
    DateTime UploadedAt);