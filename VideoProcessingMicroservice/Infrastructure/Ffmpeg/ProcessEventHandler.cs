namespace VideoProcessingMicroservice.Infrastructure.Ffmpeg;

public class ProcessEventHandler
{
    public Func<Task>? ProcessStarting { get; set; }
    public Func<string, Task>? StandardOutputReceived { get; set; }
    public Func<string, Task>? StandardErrorReceived { get; set; }
    public Func<TimeSpan, Task>? ProcessFinished { get; set; }
}