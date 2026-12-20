using LocalCamViewer.Core;
using LocalCamViewer.Web.Services;
using LocalCamViewer.Web.ViewModels;
using Microsoft.AspNetCore.Mvc;

namespace LocalCamViewer.Web.Controllers;

public class LiveController : Controller
{
    private readonly CameraCatalog _catalog;
    private readonly Go2RtcClient _go2rtc;
    private readonly FfmpegService _ffmpeg;
    private readonly RecordingService _recording;
    private readonly SnapshotService _snapshots;

    public LiveController(
        CameraCatalog catalog,
        Go2RtcClient go2rtc,
        FfmpegService ffmpeg,
        RecordingService recording,
        SnapshotService snapshots)
    {
        _catalog = catalog;
        _go2rtc = go2rtc;
        _ffmpeg = ffmpeg;
        _recording = recording;
        _snapshots = snapshots;
    }

    [HttpGet("/live/{id:int}")]
    public async Task<IActionResult> Index(int id, string stream = "main", CancellationToken cancellationToken = default)
    {
        var camera = await _catalog.GetAsync(id, cancellationToken);
        if (camera is null)
        {
            return NotFound();
        }

        var useSub = string.Equals(stream, "sub", StringComparison.OrdinalIgnoreCase) &&
                     !string.IsNullOrWhiteSpace(camera.SubstreamRtspUrl);
        var status = await _go2rtc.GetStatusAsync(cancellationToken);
        var model = new LiveViewModel
        {
            Camera = camera,
            UseSubstream = useSub,
            Go2RtcOnline = status.Online,
            FfmpegAvailable = _ffmpeg.IsAvailable,
            IsRecording = _recording.IsRecording(camera.Id),
            StreamName = camera.IsDemo ? StreamNames.Demo : StreamNames.ForCamera(camera.Id, useSub),
            Flash = TempData["Flash"] as string
        };
        return View(model);
    }

    [HttpPost("/live/{id:int}/snapshot")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Snapshot(int id, string stream = "main", CancellationToken cancellationToken = default)
    {
        var camera = await _catalog.GetAsync(id, cancellationToken);
        if (camera is null)
        {
            return NotFound();
        }

        var result = await _snapshots.CaptureAsync(camera, string.Equals(stream, "sub", StringComparison.OrdinalIgnoreCase), cancellationToken);
        TempData["Flash"] = result.Message;
        return RedirectToAction(nameof(Index), new { id, stream });
    }

    [HttpPost("/live/{id:int}/record/start")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> StartRecord(int id, string stream = "main", CancellationToken cancellationToken = default)
    {
        var camera = await _catalog.GetAsync(id, cancellationToken);
        if (camera is null)
        {
            return NotFound();
        }

        var result = await _recording.StartAsync(camera, string.Equals(stream, "sub", StringComparison.OrdinalIgnoreCase), cancellationToken);
        TempData["Flash"] = result.Message;
        return RedirectToAction(nameof(Index), new { id, stream });
    }

    [HttpPost("/live/{id:int}/record/stop")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> StopRecord(int id, string stream = "main")
    {
        var result = await _recording.StopAsync(id);
        TempData["Flash"] = result.Message;
        return RedirectToAction(nameof(Index), new { id, stream });
    }
}
