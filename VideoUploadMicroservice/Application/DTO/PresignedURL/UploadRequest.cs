namespace VideoUploadMicroservice.Application.DTO.PresignedURL;

public record UploadRequest(string FileName, long FileSize, string Title, string Description);