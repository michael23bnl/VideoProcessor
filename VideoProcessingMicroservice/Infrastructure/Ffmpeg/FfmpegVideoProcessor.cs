using System.Diagnostics;
using VideoProcessingMicroservice.Application.Abstractions;
using VideoProcessingMicroservice.Core;
using VideoProcessingMicroservice.Infrastructure.Metrics;

namespace VideoProcessingMicroservice.Infrastructure.Ffmpeg;

public class FfmpegVideoProcessor : IVideoProcessor
{
    private readonly ProcessRunner _processRunner;
    private readonly FfmpegCommandFactory _commandFactory;
    private readonly FfmpegOptions _options;
    private readonly string _ffmpegPath;
    private readonly FfmpegMetrics _metrics;
    private readonly ILogger<FfmpegVideoProcessor> _logger;

    public FfmpegVideoProcessor(
        ProcessRunner processRunner,
        FfmpegCommandFactory commandFactory,
        FfmpegOptions options,
        IConfiguration config,
        FfmpegMetrics metrics,
        ILogger<FfmpegVideoProcessor> logger)
    {
        _processRunner = processRunner;
        _commandFactory = commandFactory;
        _options = options;
        _ffmpegPath = config["FFmpeg:Path"]!;
        _metrics = metrics;
        _logger = logger;
    }

    public async Task ProcessAsync(
        Stream input,
        string inputPath,
        string outputDir,
        AdaptiveFormat format,
        CancellationToken cancellationToken)
    {
        await using (var fs = File.Create(inputPath))
            await input.CopyToAsync(fs, cancellationToken);
        
        var command = _commandFactory.Create(
            _ffmpegPath,
            inputPath,
            outputDir,
            _options);

        try
        {
            var result = await _processRunner.RunCommandAsync(
                command,
                cancellationToken: cancellationToken);

            if (!result.IsSuccessful)
                throw new Exception($"FFmpeg error:\n{result.StandardError}");
            
            var files = Directory.GetFiles(
                outputDir,
                "*",
                SearchOption.AllDirectories);

            long outputSize = files.Sum(file => new FileInfo(file).Length);

            int segmentCount = files.Count(file =>
                Path.GetExtension(file).Equals(
                    ".m4s",
                    StringComparison.OrdinalIgnoreCase));

            double outputSizeMb = outputSize / (1024.0 * 1024.0);
            
            _metrics.Record(result);

            _logger.LogInformation(
                "FFmpeg processing completed. Execution time: {ExecutionTime} sec, " +
                "CPU time: {CpuTime} sec, Average CPU: {AverageCpu}%, Peak RAM: {PeakRam} MB, " +
                "Output size: {OutputSize} MB, Segment count: {SegmentCount}",
                result.ExecutionTime.TotalSeconds,
                result.TotalProcessorTime.TotalSeconds,
                result.AverageCpuUsagePercent,
                result.PeakMemoryMb,
                outputSizeMb,
                segmentCount);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error during FFmpeg processing");
            throw;
        }
    }

    public async Task ConvertToSpecificResolutionAsync(
        Stream input,
        Stream output,
        string resolution,
        CancellationToken cancellationToken)
    {
    }
}

/*
public class FfmpegVideoProcessor : IVideoProcessor
{
    private readonly string _ffmpegPath;

    public FfmpegVideoProcessor(IConfiguration config)
    {
        _ffmpegPath = config["FFmpeg:Path"]!;
    }
    
    public async Task ProcessAsync(
        Stream input,
        string inputPath,
        string outputDir,
        AdaptiveFormat format,
        CancellationToken cancellationToken)
    {
        await using (var fs = File.Create(inputPath))
            await input.CopyToAsync(fs, cancellationToken);

        string args = format switch
        {
            AdaptiveFormat.Hls => $@"
                -hide_banner -y 
                -i ""{inputPath}""
                -filter_complex ""[0:v]split=3[v0][v1][v2];
                [v0]scale=w=-2:h=360[v0out];
                [v1]scale=w=-2:h=480[v1out];
                [v2]scale=w=-2:h=720[v2out]""
                -map ""[v0out]"" -map 0:a -c:v:0 libx264 -profile:v:0 high -b:v:0 800k -g 48
                -map ""[v1out]"" -map 0:a -c:v:1 libx264 -profile:v:1 high -b:v:1 1500k -g 48
                -map ""[v2out]"" -map 0:a -c:v:2 libx264 -profile:v:2 high -b:v:2 3000k -g 48
                -c:a aac -b:a 128k -ac 2
                -f hls
                -var_stream_map ""v:0,a:0,name:360p v:1,a:1,name:480p v:2,a:2,name:720p""
                -hls_time 4
                -hls_list_size 0
                -hls_segment_filename ""{outputDir}\%v_%06d.ts""
                -master_pl_name master.m3u8
                ""{outputDir}\%v.m3u8""
                ".Replace("\r", "").Replace("\n", " "),
            
            AdaptiveFormat.Dash => $@"
                -hide_banner -y
                -i ""{inputPath}""
                -filter_complex ""[0:v]split=3[v0][v1][v2];
                [v0]scale=-2:360,setsar=1,setdar=16/9[v0out];
                [v1]scale=-2:480,setsar=1,setdar=16/9[v1out];
                [v2]scale=-2:720,setsar=1,setdar=16/9[v2out]""
                -map ""[v0out]""
                -map ""[v1out]""
                -map ""[v2out]""
                -map 0:a:0
                -c:v libx264
                -profile:v high
                -b:v:0 600k -maxrate:v:0 700k -bufsize:v:0 1200k
                -b:v:1 1000k -maxrate:v:1 1100k -bufsize:v:1 2000k
                -b:v:2 2500k -maxrate:v:2 2700k -bufsize:v:2 5000k
                -c:a aac
                -b:a 128k
                -ac 2
                -g 48 -keyint_min 48 -sc_threshold 0
                -seg_duration 4
                -use_template 1
                -use_timeline 1
                -init_seg_name ""init_$RepresentationID$.$ext$""
                -media_seg_name ""chunk_$RepresentationID$_$Number%05d$.$ext$""
                -adaptation_sets ""id=0,streams=0,1,2 id=1,streams=3""
                -f dash
                ""{outputDir}/manifest.mpd""
                ".Replace("\r", "").Replace("\n", " "),
            
            AdaptiveFormat.Cmaf => $@"
                -hide_banner -y 
                -i ""{inputPath}""
                -filter_complex ""[0:v]split=3[v0][v1][v2];
                [v0]scale=w=-2:h=360,setsar=1,setdar=16/9[v0out];
                [v1]scale=w=-2:h=480,setsar=1,setdar=16/9[v1out];
                [v2]scale=w=-2:h=720,setsar=1,setdar=16/9[v2out]""
                -map ""[v0out]"" -c:v:0 libx264 -profile:v:0 high -b:v:0 800k
                -map ""[v1out]"" -c:v:1 libx264 -profile:v:1 high -b:v:1 1500k
                -map ""[v2out]"" -c:v:2 libx264 -profile:v:2 high -b:v:2 3000k
                -map 0:a:0 -c:a aac -b:a 128k -ac 2
                -g 48 -keyint_min 48 -sc_threshold 0
                -f dash
                -dash_segment_type mp4
                -seg_duration 4
                -use_template 1
                -use_timeline 1
                -init_seg_name ""init_$RepresentationID$.$ext$""
                -media_seg_name ""chunk_$RepresentationID$_$Number%05d$.$ext$""
                -adaptation_sets ""id=0,streams=v id=1,streams=a""
                -hls_playlist 1
                -hls_master_name master.m3u8
                ""{outputDir}/manifest.mpd""
                ".Replace("\r", "").Replace("\n", " ")
        };
        
        // при мультибиттрейтном кодировании нужно явно задавать -sc_threshold 0 и -keyint_min для каждого 
        //     потока, чтобы ключевые кадры идеально совпадали, иначе плееры будут зависать при переключении качества
        
        
        
         // AdaptiveFormat.Dash => $@"
         //        -hide_banner -y
         //        -i ""{inputPath}""
         //        -filter_complex ""[0:v]split=3[v0][v1][v2];
         //        [v0]scale=-2:360,setsar=1,setdar=16/9[v0out];
         //        [v1]scale=-2:480,setsar=1,setdar=16/9[v1out];
         //        [v2]scale=-2:720,setsar=1,setdar=16/9[v2out]""
         //        -map ""[v0out]"" -map 0:a -c:v:0 libx264 -profile:v:0 high -b:v:0 800k -g 48 -keyint_min 48
         //        -map ""[v1out]"" -map 0:a -c:v:1 libx264 -profile:v:1 high -b:v:1 1500k -g 48 -keyint_min 48
         //        -map ""[v2out]"" -map 0:a -c:v:2 libx264 -profile:v:2 high -b:v:2 3000k -g 48 -keyint_min 48
         //        -c:a aac -b:a 128k -ac 2
         //        -f dash
         //        -window_size 0
         //        -extra_window_size 0
         //        -remove_at_exit 0
         //        -seg_duration 4
         //        -use_template 1
         //        -use_timeline 1
         //        -init_seg_name ""init_$RepresentationID$.$ext$""
         //        -media_seg_name ""chunk_$RepresentationID$_$Number%05d$.$ext$""
         //        -adaptation_sets ""id=0,streams=v id=1,streams=a""
         //        ""{outputDir}/manifest.mpd""
         //    ".Replace("\r", "").Replace("\n", " ")
         
        
        var startInfo = new ProcessStartInfo
        {
            FileName = _ffmpegPath,
            Arguments = args,
            RedirectStandardError = true,
            RedirectStandardOutput = true,
            UseShellExecute = false,
            CreateNoWindow = true
        };

        using var process = Process.Start(startInfo)!;

        var stderr = await process.StandardError.ReadToEndAsync(cancellationToken);
        await process.WaitForExitAsync(cancellationToken);
        
        if (process.ExitCode != 0)
            throw new Exception($"FFmpeg error:\n{stderr}");
    }

    public async Task ConvertToSpecificResolutionAsync(
        Stream input,
        Stream output,
        string resolution,
        CancellationToken cancellationToken)
    {
        if (!File.Exists(_ffmpegPath))
            throw new FileNotFoundException("ffmpeg.exe не найден", _ffmpegPath);

        var args = $@"
            -y 
            -i pipe:0 
            -vf scale={resolution}
            -c:v libx264 
            -preset fast 
            -c:a aac 
            -movflags frag_keyframe+empty_moov 
            -f mp4 
            pipe:1".Replace("\r", "").Replace("\n", " ");

        var startInfo = new ProcessStartInfo
        {
            FileName = _ffmpegPath,
            Arguments = args,
            RedirectStandardInput = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            CreateNoWindow = true
        };

        using var process = Process.Start(startInfo);

        var stderr = process.StandardError.ReadToEndAsync(cancellationToken);

        // копируем поток видео в stdin
        var inputTask = Task.Run(async () =>
        {
            await input.CopyToAsync(process.StandardInput.BaseStream, cancellationToken);
            process.StandardInput.Close(); // закрываем stdin, чтобы ffmpeg понял EOF
        }, cancellationToken);

        // копируем stdout ffmpeg в выходной поток
        var outputTask = process.StandardOutput.BaseStream.CopyToAsync(output, cancellationToken);

        await Task.WhenAll(inputTask, outputTask);

        await process.WaitForExitAsync(cancellationToken);
    }
}

*/