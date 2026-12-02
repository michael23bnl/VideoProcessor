namespace Shared.Events;

public record VideoProcessingCompletedEvent(Guid Id, string Format, string S3Key);