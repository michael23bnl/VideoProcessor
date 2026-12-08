using System.Diagnostics.Metrics;
using VideoProcessingMicroservice.Infrastructure.Ffmpeg;

namespace VideoProcessingMicroservice.Infrastructure.Metrics;

public class FfmpegMetrics
{
    private readonly Meter _meter;

    private readonly Histogram<double> _executionTime;
    private readonly Histogram<double> _cpuTime;
    private readonly Histogram<double> _cpuUsage;
    private readonly Histogram<double> _peakMemory;

    public FfmpegMetrics()
    {
        _meter = new Meter("VideoProcessingMicroservice.FFmpeg");
        
        _executionTime = _meter.CreateHistogram<double>("ffmpeg.execution_time", "s");
        _cpuTime = _meter.CreateHistogram<double>("ffmpeg.cpu_time", "s");
        _cpuUsage = _meter.CreateHistogram<double>("ffmpeg.cpu_usage", "%");
        _peakMemory = _meter.CreateHistogram<double>("ffmpeg.peak_memory", "MB");
    }

    public void Record(ProcessExecutionResult result)
    {
        _executionTime.Record(result.ExecutionTime.TotalSeconds);
        _cpuTime.Record(result.TotalProcessorTime.TotalSeconds);
        _cpuUsage.Record(result.AverageCpuUsagePercent);
        _peakMemory.Record(result.PeakMemoryMb);
    }
}