namespace VideoProcessingMicroservice.Infrastructure.Ffmpeg;

public class ProcessExecutionResult
{
    public int ExitCode { get; init; }

    public string StandardOutput { get; init; } = string.Empty;
    public string StandardError { get; init; } = string.Empty;

    public TimeSpan ExecutionTime { get; init; }
    public TimeSpan TotalProcessorTime { get; init; }

    public double AverageCpuUsagePercent { get; init; }
    public long PeakMemoryBytes { get; init; }

    public double PeakMemoryMb =>
        PeakMemoryBytes / 1024d / 1024d;

    public bool IsSuccessful => ExitCode == 0;
}