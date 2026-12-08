namespace VideoProcessingMicroservice.Infrastructure.Ffmpeg;

public class FfmpegCommandFactory
{
    public ProcessCommand Create(
        string ffmpegPath,
        string inputPath,
        string outputDir,
        FfmpegOptions options)
    {
        var arguments = new List<string>
        {
            "-hide_banner",
            "-benchmark",
            "-y",
            "-nostdin",
            "-nostats",
            "-progress", "pipe:1",

            "-i", inputPath,

            "-filter_complex_threads", options.Threads.ToString(),
            "-filter_complex",
            "[0:v]split=3[v0][v1][v2];" +
            "[v0]scale=w=-2:h=360,setsar=1,setdar=16/9[v0out];" +
            "[v1]scale=w=-2:h=480,setsar=1,setdar=16/9[v1out];" +
            "[v2]scale=w=-2:h=720,setsar=1,setdar=16/9[v2out]",

            "-map", "[v0out]",
            "-c:v:0", "libx264",
            "-profile:v:0", "high",
            "-preset", options.Preset,
            "-threads:v:0", options.Threads.ToString(),
            "-b:v:0", "800k",

            "-map", "[v1out]",
            "-c:v:1", "libx264",
            "-profile:v:1", "high",
            "-threads:v:1", options.Threads.ToString(),
            "-b:v:1", "1500k",

            "-map", "[v2out]",
            "-c:v:2", "libx264",
            "-profile:v:2", "high",
            "-threads:v:2", options.Threads.ToString(),
            "-b:v:2", "3000k",

            "-map", "0:a:0?",
            "-c:a", "aac",
            "-b:a", $"{options.AudioBitrate}k",
            "-ac", options.AudioChannels.ToString(),

            "-g", options.GopSize.ToString(),
            "-keyint_min", options.GopSize.ToString(),
            "-sc_threshold", "0",

            "-f", "dash",
            "-dash_segment_type", "mp4",
            "-seg_duration", options.SegmentDuration.ToString(),

            "-use_template", "1",
            "-use_timeline", "1",

            "-init_seg_name", "init_$RepresentationID$.$ext$",
            "-media_seg_name", "chunk_$RepresentationID$_$Number%05d$.$ext$",

            "-hls_playlist", "1",
            "-hls_master_name", "master.m3u8",

            $"{outputDir.Replace('\\', '/')}/manifest.mpd"
        };
        
        // var arguments = new List<string>
        // {
        //     "-hide_banner",
        //     "-y",
        //     "-nostdin",
        //     "-nostats",
        //     "-progress", "pipe:1",
        //
        //     "-i", inputPath,
        //
        //     "-filter_complex",
        //     "[0:v]split=3[v0][v1][v2];" +
        //     "[v0]scale=w=-2:h=360,setsar=1,setdar=16/9[v0out];" +
        //     "[v1]scale=w=-2:h=480,setsar=1,setdar=16/9[v1out];" +
        //     "[v2]scale=w=-2:h=720,setsar=1,setdar=16/9[v2out]",
        //
        //     "-map", "[v0out]",
        //     "-c:v:0", "libx264",
        //     "-profile:v:0", "high",
        //     "-preset", options.Preset,
        //     "-threads", options.Threads.ToString(),
        //     "-b:v:0", "800k",
        //
        //     "-map", "[v1out]",
        //     "-c:v:1", "libx264",
        //     "-profile:v:1", "high",
        //     "-b:v:1", "1500k",
        //
        //     "-map", "[v2out]",
        //     "-c:v:2", "libx264",
        //     "-profile:v:2", "high",
        //     "-b:v:2", "3000k",
        //
        //     "-map", "0:a:0?",
        //     "-c:a", "aac",
        //     "-b:a", $"{options.AudioBitrate}k",
        //     "-ac", options.AudioChannels.ToString(),
        //
        //     "-g", options.GopSize.ToString(),
        //     "-keyint_min", options.GopSize.ToString(),
        //     "-sc_threshold", "0",
        //
        //     "-f", "dash",
        //     "-dash_segment_type", "mp4",
        //     "-seg_duration", options.SegmentDuration.ToString(),
        //
        //     "-use_template", "1",
        //     "-use_timeline", "1",
        //     
        //     "-init_seg_name", "init_$RepresentationID$.$ext$",
        //     "-media_seg_name", "chunk_$RepresentationID$_$Number%05d$.$ext$",
        //
        //     "-hls_playlist", "1",
        //     "-hls_master_name", "master.m3u8",
        //
        //     $"{outputDir.Replace('\\', '/')}/manifest.mpd"
        // };
        
        return new ProcessCommand(ffmpegPath, arguments);
    }
}