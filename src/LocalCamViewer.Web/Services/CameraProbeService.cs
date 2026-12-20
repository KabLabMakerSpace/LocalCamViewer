using LocalCamViewer.Core;
using LocalCamViewer.Core.Models;

namespace LocalCamViewer.Web.Services;

public class CameraProbeService
{
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly FfmpegService _ffmpeg;
    private readonly Go2RtcClient _go2rtc;
    private readonly DemoStreamService _demo;
    private readonly ILogger<CameraProbeService> _logger;

    public CameraProbeService(
        IHttpClientFactory httpClientFactory,
        FfmpegService ffmpeg,
        Go2RtcClient go2rtc,
        DemoStreamService demo,
        ILogger<CameraProbeService> logger)
    {
        _httpClientFactory = httpClientFactory;
        _ffmpeg = ffmpeg;
        _go2rtc = go2rtc;
        _demo = demo;
        _logger = logger;
    }

    public async Task<ProbeResult> TestAsync(Camera camera, CancellationToken cancellationToken = default)
    {
        if (camera.IsDemo)
        {
            var jpeg = _demo.RenderJpeg(320, 180, substream: false);
            return jpeg.Length > 0
                ? new ProbeResult(true, "Demo test pattern is available locally.")
                : new ProbeResult(false, "Demo renderer failed.");
        }

        if (!string.IsNullOrWhiteSpace(camera.SnapshotUrl))
        {
            var snapshot = await TrySnapshotUrlAsync(camera.SnapshotUrl, cancellationToken);
            if (snapshot.Success)
            {
                return snapshot;
            }
        }

        var go2rtc = await _go2rtc.GetStatusAsync(cancellationToken);
        if (go2rtc.Online)
        {
            try
            {
                var name = $"probe-{Guid.NewGuid():N}";
                await _go2rtc.UpsertStreamAsync(name, camera.PrimaryRtspUrl, cancellationToken);
                var frame = await _go2rtc.GetJpegAsync(name, cancellationToken);
                await _go2rtc.DeleteStreamAsync(name, cancellationToken);
                if (frame is { Length: > 0 })
                {
                    return new ProbeResult(true, "go2rtc pulled a frame from the RTSP stream.");
                }
            }
            catch (Exception ex)
            {
                _logger.LogDebug(ex, "go2rtc probe failed for {Url}", RtspUrlMasker.Mask(camera.PrimaryRtspUrl));
            }
        }

        if (_ffmpeg.IsAvailable)
        {
            return await _ffmpeg.ProbeRtspAsync(camera.PrimaryRtspUrl, cancellationToken);
        }

        var tcp = await TryTcpAsync(camera.PrimaryRtspUrl, cancellationToken);
        return tcp
            ? new ProbeResult(true, "Camera host accepted a TCP connection on the RTSP port. Install ffmpeg or start go2rtc for a full stream test.")
            : new ProbeResult(false, "Could not reach the camera. Check the LAN IP, credentials, and that RTSP is enabled.");
    }

    public async Task<bool> IsOnlineAsync(Camera camera, CancellationToken cancellationToken = default)
    {
        if (!camera.Enabled)
        {
            return false;
        }

        if (camera.IsDemo)
        {
            return true;
        }

        // Dashboard status uses a fast LAN reachability check so unreachable cameras
        // cannot stall the whole grid for tens of seconds.
        return await TryTcpAsync(camera.PrimaryRtspUrl, cancellationToken);
    }

    private async Task<ProbeResult> TrySnapshotUrlAsync(string url, CancellationToken cancellationToken)
    {
        try
        {
            var client = _httpClientFactory.CreateClient("snapshots");
            using var response = await client.GetAsync(url, cancellationToken);
            if (!response.IsSuccessStatusCode)
            {
                return new ProbeResult(false, $"Snapshot URL returned HTTP {(int)response.StatusCode}.");
            }

            var bytes = await response.Content.ReadAsByteArrayAsync(cancellationToken);
            return bytes.Length > 32
                ? new ProbeResult(true, "Snapshot URL returned an image.")
                : new ProbeResult(false, "Snapshot URL returned an empty response.");
        }
        catch (Exception ex)
        {
            return new ProbeResult(false, $"Snapshot URL failed: {RtspUrlMasker.MaskAll(ex.Message)}");
        }
    }

    private static async Task<bool> TryTcpAsync(string rtspUrl, CancellationToken cancellationToken)
    {
        if (!Uri.TryCreate(rtspUrl, UriKind.Absolute, out var uri))
        {
            return false;
        }

        var port = uri.IsDefaultPort ? 554 : uri.Port;
        try
        {
            using var client = new System.Net.Sockets.TcpClient();
            using var cts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            cts.CancelAfter(TimeSpan.FromSeconds(2));
            await client.ConnectAsync(uri.Host, port, cts.Token);
            return client.Connected;
        }
        catch
        {
            return false;
        }
    }
}
