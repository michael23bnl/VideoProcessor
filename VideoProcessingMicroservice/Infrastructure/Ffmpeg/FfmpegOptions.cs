namespace VideoProcessingMicroservice.Infrastructure.Ffmpeg;

public class FfmpegOptions
{
    public string Preset { get; set; } = "medium";
    public int Threads { get; set; } = 0;

    public int AudioBitrate { get; set; } = 128;
    public int AudioChannels { get; set; } = 2;

    public int GopSize { get; set; } = 48;
    public int SegmentDuration { get; set; } = 4;
}