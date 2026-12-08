namespace VideoProcessingMicroservice.Infrastructure.Ffmpeg;

public class ProcessCommand
{
    public string ExecutableFile { get; }
    public IReadOnlyList<string> Arguments { get; }

    public ProcessCommand(string executableFile, IEnumerable<string> arguments)
    {
        ExecutableFile = executableFile;
        Arguments = arguments.ToArray();
    }
}