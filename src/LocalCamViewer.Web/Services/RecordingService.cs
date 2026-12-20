using System.Collections.Concurrent;
using System.Diagnostics;
using LocalCamViewer.Core;
using LocalCamViewer.Core.Models;

namespace LocalCamViewer.Web.Services;

public class RecordingService
{
    private readonly ConcurrentDictionary<int, RecordingSession> _sessions = new();
    private readonly FfmpegService _ffmpeg;
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<RecordingService> _logger;

    public RecordingService(FfmpegService ffmpeg, IServiceScopeFactory scopeFactory, ILogger<RecordingService> logger)
    {
        _ffmpeg = ffmpeg;
        _scopeFactory = scopeFactory;
        _logger = logger;
    }

    public bool IsRecording(int cameraId) => _sessions.ContainsKey(cameraId);

    public IReadOnlyCollection<int> ActiveCameraIds => _sessions.Keys.ToArray();

    public async Task<RecordingResult> StartAsync(Camera camera, bool substream, CancellationToken cancellationToken = default)
    {
        if (!_ffmpeg.IsAvailable)
        {
            return new RecordingResult(false, "ffmpeg is not installed. Install ffmpeg to record clips locally.");
        }

        if (_sessions.ContainsKey(camera.Id))
        {
            return new RecordingResult(false, "This camera is already recording.");
        }

        using var scope = _scopeFactory.CreateScope();
        var settings = scope.ServiceProvider.GetRequiredService<SettingsService>();
        var directory = await settings.ClipsDirectoryAsync(cancellationToken);
        var fileName = $"{DateTime.Now:yyyyMMdd-HHmmss}-{SnapshotService.Sanitize(camera.Name)}.mp4";
        var output = Path.Combine(directory, fileName);

        string arguments;
        if (camera.IsDemo)
        {
            arguments = $"-y -re -f lavfi -i testsrc=size=1280x720:rate=15 -c:v libx264 -pix_fmt yuv420p -movflags +faststart \"{output}\"";
        }
        else
        {
            var url = substream && !string.IsNullOrWhiteSpace(camera.SubstreamRtspUrl)
                ? camera.SubstreamRtspUrl
                : camera.PrimaryRtspUrl;
            arguments = $"-y -rtsp_transport tcp -i \"{url}\" -c copy -movflags +faststart \"{output}\"";
        }

        try
        {
            var process = _ffmpeg.StartRecording(arguments);
            var session = new RecordingSession(camera.Id, fileName, output, process, DateTime.UtcNow);
            if (!_sessions.TryAdd(camera.Id, session))
            {
                TryKill(process);
                return new RecordingResult(false, "This camera is already recording.");
            }

            _ = Task.Run(() => DrainAsync(process), CancellationToken.None);
            _logger.LogInformation("Recording camera {CameraId} to {File}", camera.Id, fileName);
            return new RecordingResult(true, $"Recording to {fileName}", fileName);
        }
        catch (Exception ex)
        {
            return new RecordingResult(false, RtspUrlMasker.MaskAll(ex.Message));
        }
    }

    public async Task<RecordingResult> StopAsync(int cameraId)
    {
        if (!_sessions.TryRemove(cameraId, out var session))
        {
            return new RecordingResult(false, "This camera is not recording.");
        }

        try
        {
            if (!session.Process.HasExited)
            {
                try
                {
                    await session.Process.StandardInput.WriteLineAsync("q");
                    await session.Process.StandardInput.FlushAsync();
                }
                catch
                {
                    // ffmpeg may already be shutting down
                }

                var exited = session.Process.WaitForExit(4000);
                if (!exited)
                {
                    TryKill(session.Process);
                }
            }
        }
        finally
        {
            session.Process.Dispose();
        }

        var exists = File.Exists(session.OutputPath) && new FileInfo(session.OutputPath).Length > 0;
        return exists
            ? new RecordingResult(true, $"Saved clip {session.FileName}", session.FileName)
            : new RecordingResult(false, "Recording stopped, but no clip file was written. Check ffmpeg and the camera stream.");
    }

    private static async Task DrainAsync(Process process)
    {
        try
        {
            await process.StandardError.ReadToEndAsync();
        }
        catch
        {
            // ignored
        }
    }

    private static void TryKill(Process process)
    {
        try
        {
            if (!process.HasExited)
            {
                process.Kill(entireProcessTree: true);
            }
        }
        catch
        {
            // ignored
        }
    }

    private sealed record RecordingSession(int CameraId, string FileName, string OutputPath, Process Process, DateTime StartedAt);
}

public record RecordingResult(bool Success, string Message, string? FileName = null);
