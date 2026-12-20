using LocalCamViewer.Core;
using LocalCamViewer.Core.Models;

namespace LocalCamViewer.Web.Services;

public class SnapshotService
{
    private readonly SettingsService _settings;
    private readonly Go2RtcClient _go2rtc;
    private readonly DemoStreamService _demo;
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly ILogger<SnapshotService> _logger;

    public SnapshotService(
        SettingsService settings,
        Go2RtcClient go2rtc,
        DemoStreamService demo,
        IHttpClientFactory httpClientFactory,
        ILogger<SnapshotService> logger)
    {
        _settings = settings;
        _go2rtc = go2rtc;
        _demo = demo;
        _httpClientFactory = httpClientFactory;
        _logger = logger;
    }

    public async Task<SnapshotResult> CaptureAsync(Camera camera, bool substream = false, CancellationToken cancellationToken = default)
    {
        byte[]? jpeg = null;
        string source;

        if (camera.IsDemo)
        {
            jpeg = _demo.RenderJpeg(substream ? 640 : 1280, substream ? 360 : 720, substream);
            source = "demo";
        }
        else if (!string.IsNullOrWhiteSpace(camera.SnapshotUrl) && !substream)
        {
            jpeg = await TryDownloadAsync(camera.SnapshotUrl, cancellationToken);
            source = "snapshot-url";
        }
        else
        {
            jpeg = null;
            source = "go2rtc";
        }

        if (jpeg is null && !camera.IsDemo)
        {
            jpeg = await _go2rtc.GetJpegAsync(StreamNames.ForCamera(camera.Id, substream), cancellationToken);
            source = "go2rtc";
        }

        if (jpeg is null || jpeg.Length < 32)
        {
            return new SnapshotResult(false, null, "Unable to capture a snapshot. Start go2rtc, set a snapshot URL, or check the camera.");
        }

        var directory = await _settings.SnapshotsDirectoryAsync(cancellationToken);
        var safeName = Sanitize(camera.Name);
        var fileName = $"{DateTime.Now:yyyyMMdd-HHmmss}-{safeName}-{(substream ? "sub" : "main")}.jpg";
        var path = Path.Combine(directory, fileName);
        await File.WriteAllBytesAsync(path, jpeg, cancellationToken);
        _logger.LogInformation("Saved snapshot {File} from {Source} for camera {CameraId}", fileName, source, camera.Id);
        return new SnapshotResult(true, fileName, $"Saved {fileName}");
    }

    private async Task<byte[]?> TryDownloadAsync(string url, CancellationToken cancellationToken)
    {
        try
        {
            var client = _httpClientFactory.CreateClient("snapshots");
            return await client.GetByteArrayAsync(url, cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogDebug(ex, "Snapshot URL download failed for {Url}", RtspUrlMasker.Mask(url));
            return null;
        }
    }

    internal static string Sanitize(string name)
    {
        var invalid = Path.GetInvalidFileNameChars();
        var cleaned = new string(name.Select(ch => invalid.Contains(ch) ? '-' : ch).ToArray()).Trim();
        return string.IsNullOrWhiteSpace(cleaned) ? "camera" : cleaned.Replace(' ', '-');
    }
}

public record SnapshotResult(bool Success, string? FileName, string Message);
