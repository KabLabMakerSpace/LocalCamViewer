using System.Diagnostics;
using LocalCamViewer.Core;

namespace LocalCamViewer.Web.Services;

public class FfmpegService
{
    private readonly ILogger<FfmpegService> _logger;
    private readonly Lazy<string?> _ffmpegPath;
    private readonly Lazy<string?> _ffprobePath;

    public FfmpegService(ILogger<FfmpegService> logger)
    {
        _logger = logger;
        _ffmpegPath = new Lazy<string?>(() => FindOnPath("ffmpeg"));
        _ffprobePath = new Lazy<string?>(() => FindOnPath("ffprobe"));
    }

    public bool IsAvailable => _ffmpegPath.Value is not null;

    public string? ExecutablePath => _ffmpegPath.Value;

    public async Task<ProbeResult> ProbeRtspAsync(string url, CancellationToken cancellationToken = default)
    {
        if (_ffprobePath.Value is null && _ffmpegPath.Value is null)
        {
            return new ProbeResult(false, "ffmpeg/ffprobe is not installed. Install ffmpeg to test RTSP connectivity.");
        }

        var exe = _ffprobePath.Value ?? _ffmpegPath.Value!;
        var args = _ffprobePath.Value is not null
            ? $"-v error -rtsp_transport tcp -timeout 5000000 -i \"{url}\" -show_entries stream=codec_type -of csv=p=0"
            : $"-hide_banner -rtsp_transport tcp -i \"{url}\" -t 1 -f null -";

        var result = await RunAsync(exe, args, TimeSpan.FromSeconds(8), cancellationToken);
        if (result.ExitCode == 0)
        {
            return new ProbeResult(true, "Stream responded.");
        }

        var detail = RtspUrlMasker.MaskAll(string.IsNullOrWhiteSpace(result.StdErr) ? result.StdOut : result.StdErr);
        return new ProbeResult(false, string.IsNullOrWhiteSpace(detail) ? "No response from the RTSP URL." : Trim(detail));
    }

    public Process StartRecording(string arguments)
    {
        if (_ffmpegPath.Value is null)
        {
            throw new InvalidOperationException("ffmpeg is not installed.");
        }

        var start = new ProcessStartInfo
        {
            FileName = _ffmpegPath.Value,
            Arguments = arguments,
            RedirectStandardInput = true,
            RedirectStandardError = true,
            RedirectStandardOutput = true,
            UseShellExecute = false,
            CreateNoWindow = true
        };

        _logger.LogInformation("Starting ffmpeg recording");
        return Process.Start(start) ?? throw new InvalidOperationException("Unable to start ffmpeg.");
    }

    private static async Task<ProcessResult> RunAsync(string fileName, string arguments, TimeSpan timeout, CancellationToken cancellationToken)
    {
        using var process = new Process
        {
            StartInfo = new ProcessStartInfo
            {
                FileName = fileName,
                Arguments = arguments,
                RedirectStandardError = true,
                RedirectStandardOutput = true,
                UseShellExecute = false,
                CreateNoWindow = true
            }
        };

        process.Start();
        var stdoutTask = process.StandardOutput.ReadToEndAsync(cancellationToken);
        var stderrTask = process.StandardError.ReadToEndAsync(cancellationToken);
        using var timeoutCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeoutCts.CancelAfter(timeout);
        try
        {
            await process.WaitForExitAsync(timeoutCts.Token);
        }
        catch (OperationCanceledException)
        {
            try { process.Kill(entireProcessTree: true); } catch { /* ignored */ }
            return new ProcessResult(-1, string.Empty, "Timed out while probing the stream.");
        }

        return new ProcessResult(process.ExitCode, await stdoutTask, await stderrTask);
    }

    private static string? FindOnPath(string name)
    {
        var extensions = OperatingSystem.IsWindows() ? new[] { ".exe", ".cmd", "" } : new[] { "" };
        var paths = (Environment.GetEnvironmentVariable("PATH") ?? string.Empty).Split(Path.PathSeparator);
        foreach (var path in paths)
        {
            foreach (var extension in extensions)
            {
                var candidate = Path.Combine(path, name + extension);
                if (File.Exists(candidate))
                {
                    return candidate;
                }
            }
        }

        return null;
    }

    private static string Trim(string text)
    {
        text = text.ReplaceLineEndings(" ").Trim();
        return text.Length <= 280 ? text : text[..280] + "…";
    }

    private record ProcessResult(int ExitCode, string StdOut, string StdErr);
}

public record ProbeResult(bool Success, string Message);
