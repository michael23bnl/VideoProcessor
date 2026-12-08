using System.Diagnostics;
using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using VideoProcessingMicroservice.Infrastructure.Ffmpeg;

public class ProcessRunner
{
    public async Task<ProcessExecutionResult> RunCommandAsync(
        ProcessCommand command,
        ProcessEventHandler? eventHandler = null,
        CancellationToken cancellationToken = default)
    {
        using var process = new Process();

        process.StartInfo = new ProcessStartInfo
        {
            FileName = command.ExecutableFile,
            UseShellExecute = false,
            CreateNoWindow = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true
        };

        foreach (var argument in command.Arguments)
            process.StartInfo.ArgumentList.Add(argument);

        var stdout = new StringBuilder();
        var stderr = new StringBuilder();

        if (eventHandler?.ProcessStarting != null)
            await eventHandler.ProcessStarting();

        process.Start();

        var stopwatch = Stopwatch.StartNew();

        var outputTask = ReadStreamAsync(
            process.StandardOutput,
            stdout,
            eventHandler?.StandardOutputReceived);

        var errorTask = ReadStreamAsync(
            process.StandardError,
            stderr,
            eventHandler?.StandardErrorReceived);

        try
        {
            await process.WaitForExitAsync(cancellationToken);
        }
        catch (OperationCanceledException)
        {
            process.Kill(true);
            await process.WaitForExitAsync();
            throw;
        }

        await Task.WhenAll(outputTask, errorTask);

        stopwatch.Stop();

        var benchmark = stderr.ToString();
        
        Console.WriteLine("FFmpeg benchmark output:");
        Console.WriteLine(benchmark);

        var cpuMatch = Regex.Match(
            benchmark,
            @"utime=(\d+(?:\.\d+)?)s\s+stime=(\d+(?:\.\d+)?)s");

        var memoryMatch = Regex.Match(
            benchmark, 
            @"maxrss=(\d+)\s*[Kk]i?B");
        
        // info FFmpeg processing completed. Execution time: 68.4937507 sec, CPU time: 691.549 sec, Average CPU: 84.13772460168886%, Peak RAM: 817.23828125 MB конт
        // info FFmpeg processing completed. Execution time: 74.0282197 sec, CPU time: 615.578 sec, Average CPU: 69.29542122524751%, Peak RAM: 901.74609375 MB лок

        var processorTime = TimeSpan.Zero;
        long peakMemoryBytes = 0;

        if (cpuMatch.Success)
        {
            var userTime = double.Parse(
                cpuMatch.Groups[1].Value,
                CultureInfo.InvariantCulture);

            var systemTime = double.Parse(
                cpuMatch.Groups[2].Value,
                CultureInfo.InvariantCulture);

            processorTime = TimeSpan.FromSeconds(userTime + systemTime);
        }

        if (memoryMatch.Success)
        {
            peakMemoryBytes =
                long.Parse(memoryMatch.Groups[1].Value) * 1024;
        }

        var executionTime = stopwatch.Elapsed;

        var result = new ProcessExecutionResult
        {
            ExitCode = process.ExitCode,
            StandardOutput = stdout.ToString(),
            StandardError = benchmark,
            ExecutionTime = executionTime,
            TotalProcessorTime = processorTime,

            AverageCpuUsagePercent =
                executionTime.TotalMilliseconds > 0
                    ? processorTime.TotalMilliseconds /
                      executionTime.TotalMilliseconds /
                      Environment.ProcessorCount * 100
                    : 0,

            PeakMemoryBytes = peakMemoryBytes
        };

        if (eventHandler?.ProcessFinished != null)
            await eventHandler.ProcessFinished(executionTime);

        return result;
    }

    private static async Task ReadStreamAsync(
        StreamReader reader,
        StringBuilder buffer,
        Func<string, Task>? callback)
    {
        while (await reader.ReadLineAsync() is { } line)
        {
            buffer.AppendLine(line);

            if (callback != null)
                await callback(line);
        }
    }
}

/*

using System.Diagnostics;
using System.Text;

namespace VideoProcessingMicroservice.Infrastructure.Ffmpeg;

public class ProcessRunner
{
    public async Task<ProcessExecutionResult> RunCommandAsync(
        ProcessCommand command,
        ProcessEventHandler? eventHandler = null,
        CancellationToken cancellationToken = default)
    {
        using var process = new Process();

        process.StartInfo = new ProcessStartInfo
        {
            FileName = command.ExecutableFile,
            UseShellExecute = false,
            CreateNoWindow = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true
        };

        foreach (var argument in command.Arguments)
            process.StartInfo.ArgumentList.Add(argument);

        var stdout = new StringBuilder();
        var stderr = new StringBuilder();

        if (eventHandler?.ProcessStarting != null)
            await eventHandler.ProcessStarting();
        
        process.Start();

        var stopwatch = Stopwatch.StartNew();

        var outputTask = ReadStreamAsync(
            process.StandardOutput,
            stdout,
            eventHandler?.StandardOutputReceived);

        var errorTask = ReadStreamAsync(
            process.StandardError,
            stderr,
            eventHandler?.StandardErrorReceived);

        long peakMemoryBytes = 0;

        var waitTask = process.WaitForExitAsync(cancellationToken);

        try
        {
            while (!waitTask.IsCompleted)
            {
                try
                {
                    process.Refresh();
                    peakMemoryBytes = Math.Max(peakMemoryBytes, process.PeakWorkingSet64);
                }
                catch (InvalidOperationException)
                {
                    // Процесс уже завершился.
                }
        
                await Task.WhenAny(waitTask, Task.Delay(100));
            }
        
            await waitTask;
        }
        catch (OperationCanceledException)
        {
            process.Kill(true);
            await process.WaitForExitAsync();
            throw;
        }
        
        // try
        // {
        //     while (!waitTask.IsCompleted)
        //     {
        //         try
        //         {
        //             process.Refresh();
        //
        //             peakMemoryBytes = Math.Max(
        //                 peakMemoryBytes,
        //                 process.PeakWorkingSet64);
        //         }
        //         catch (InvalidOperationException)
        //         {
        //             break;
        //         }
        //
        //         await Task.WhenAny(waitTask, Task.Delay(100));
        //     }
        //
        //     await waitTask;
        // }
        // catch (OperationCanceledException)
        // {
        //     process.Kill(true);
        //     await process.WaitForExitAsync();
        //     throw;
        // }

        await Task.WhenAll(outputTask, errorTask);
        
        Console.WriteLine($"FFmpeg exit code: {process.ExitCode}");
        Console.WriteLine($"FFmpeg stderr: {stderr}");
        //Console.WriteLine($"FFmpeg stdout: {stdout}");

        stopwatch.Stop();

        var processorTime = process.TotalProcessorTime;

        var result = new ProcessExecutionResult
        {
            ExitCode = process.ExitCode,
            StandardOutput = stdout.ToString(),
            StandardError = stderr.ToString(),
            ExecutionTime = stopwatch.Elapsed,
            TotalProcessorTime = processorTime,

            AverageCpuUsagePercent =
                processorTime.TotalMilliseconds /
                stopwatch.Elapsed.TotalMilliseconds /
                Environment.ProcessorCount * 100,

            PeakMemoryBytes = peakMemoryBytes
        };

        if (eventHandler?.ProcessFinished != null)
            await eventHandler.ProcessFinished(stopwatch.Elapsed);

        return result;
    }

    private static async Task ReadStreamAsync(
        StreamReader reader,
        StringBuilder buffer,
        Func<string, Task>? callback)
    {
        while (await reader.ReadLineAsync() is { } line)
        {
            buffer.AppendLine(line);

            if (callback != null)
                await callback(line);
        }
    }
}

*/

// using System.Diagnostics;
// using System.Text;
//
// namespace VideoProcessingMicroservice.Infrastructure.Ffmpeg;
//
// public class ProcessRunner
// {
//     public async Task<ProcessExecutionResult> RunCommandAsync(
//         ProcessCommand command,
//         ProcessEventHandler? eventHandler = null,
//         CancellationToken cancellationToken = default)
//     {
//         using var process = new Process();
//
//         process.StartInfo = new ProcessStartInfo
//         {
//             FileName = command.ExecutableFile,
//             UseShellExecute = false,
//             CreateNoWindow = true,
//             RedirectStandardOutput = true,
//             RedirectStandardError = true
//         };
//
//         foreach (var argument in command.Arguments)
//             process.StartInfo.ArgumentList.Add(argument);
//
//         var stdout = new StringBuilder();
//         var stderr = new StringBuilder();
//
//         if (eventHandler?.ProcessStarting != null)
//             await eventHandler.ProcessStarting();
//
//         process.Start();
//
//         var outputTask = ReadStreamAsync(
//             process.StandardOutput,
//             stdout,
//             eventHandler?.StandardOutputReceived);
//
//         var errorTask = ReadStreamAsync(
//             process.StandardError,
//             stderr,
//             eventHandler?.StandardErrorReceived);
//
//         try
//         {
//             await process.WaitForExitAsync(cancellationToken);
//         }
//         catch (OperationCanceledException)
//         {
//             process.Kill(true);
//             await process.WaitForExitAsync();
//             throw;
//         }
//
//         await Task.WhenAll(outputTask, errorTask);
//
//         var result = new ProcessExecutionResult
//         {
//             ExitCode = process.ExitCode,
//             StandardOutput = stdout.ToString(),
//             StandardError = stderr.ToString()
//         };
//
//         if (eventHandler?.ProcessFinished != null)
//             await eventHandler.ProcessFinished(TimeSpan.Zero);
//
//         return result;
//     }
//
//     private static async Task ReadStreamAsync(
//         StreamReader reader,
//         StringBuilder buffer,
//         Func<string, Task>? callback)
//     {
//         while (await reader.ReadLineAsync() is { } line)
//         {
//             buffer.AppendLine(line);
//
//             if (callback != null)
//                 await callback(line);
//         }
//     }
// }