using LocalCamViewer.Core;
using LocalCamViewer.Web.Services;
using LocalCamViewer.Web.ViewModels;
using Microsoft.AspNetCore.Mvc;

namespace LocalCamViewer.Web.Controllers;

public class SettingsController : Controller
{
    private readonly SettingsService _settings;
    private readonly Go2RtcClient _go2rtc;
    private readonly Go2RtcSyncService _sync;
    private readonly FfmpegService _ffmpeg;
    private readonly PathResolver _paths;
    private readonly CameraCatalog _catalog;
    private readonly LocalCamViewer.Web.Data.AppDbContext _db;

    public SettingsController(
        SettingsService settings,
        Go2RtcClient go2rtc,
        Go2RtcSyncService sync,
        FfmpegService ffmpeg,
        PathResolver paths,
        CameraCatalog catalog,
        LocalCamViewer.Web.Data.AppDbContext db)
    {
        _settings = settings;
        _go2rtc = go2rtc;
        _sync = sync;
        _ffmpeg = ffmpeg;
        _paths = paths;
        _catalog = catalog;
        _db = db;
    }

    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        return View(await BuildModelAsync(cancellationToken));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Index(SettingsViewModel model, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            var current = await BuildModelAsync(cancellationToken);
            model.Go2RtcOnline = current.Go2RtcOnline;
            model.Go2RtcMessage = current.Go2RtcMessage;
            model.FfmpegAvailable = current.FfmpegAvailable;
            model.DatabasePath = current.DatabasePath;
            return View(model);
        }

        await _settings.SetAsync(SettingKeys.Go2RtcBaseUrl, model.Go2RtcBaseUrl.Trim().TrimEnd('/'), cancellationToken);
        await _settings.SetAsync(SettingKeys.MediaRoot, model.MediaRoot.Trim(), cancellationToken);
        await _settings.SetAsync(SettingKeys.DemoModeEnabled, model.DemoModeEnabled ? "true" : "false", cancellationToken);

        Directory.CreateDirectory(Path.Combine(await _settings.GetMediaRootAsync(cancellationToken), "snapshots"));
        Directory.CreateDirectory(Path.Combine(await _settings.GetMediaRootAsync(cancellationToken), "clips"));

        if (model.DemoModeEnabled)
        {
            await EnsureDemoCameraAsync(cancellationToken);
        }

        var sync = await _sync.SyncAsync(cancellationToken);
        TempData["Flash"] = $"Settings saved. {sync.Message}";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Sync(CancellationToken cancellationToken)
    {
        var sync = await _sync.SyncAsync(cancellationToken);
        TempData["Flash"] = sync.Message;
        return RedirectToAction(nameof(Index));
    }

    private async Task<SettingsViewModel> BuildModelAsync(CancellationToken cancellationToken)
    {
        var status = await _go2rtc.GetStatusAsync(cancellationToken);
        return new SettingsViewModel
        {
            Go2RtcBaseUrl = await _settings.GetGo2RtcBaseUrlAsync(cancellationToken),
            MediaRoot = await _settings.GetMediaRootAsync(cancellationToken),
            DemoModeEnabled = await _settings.GetDemoModeEnabledAsync(cancellationToken),
            Go2RtcOnline = status.Online,
            Go2RtcMessage = status.Message,
            FfmpegAvailable = _ffmpeg.IsAvailable,
            DatabasePath = _paths.DatabasePath,
            SyncMessage = TempData["Flash"] as string
        };
    }

    private async Task EnsureDemoCameraAsync(CancellationToken cancellationToken)
    {
        if (_db.Cameras.Any(c => c.IsDemo))
        {
            return;
        }

        var now = DateTime.UtcNow;
        _db.Cameras.Add(new LocalCamViewer.Core.Models.Camera
        {
            Name = "Demo Test Pattern",
            Group = "Demo",
            PrimaryRtspUrl = "demo://local/test-pattern",
            SubstreamRtspUrl = "demo://local/test-pattern-sub",
            Enabled = true,
            SortOrder = 0,
            IsDemo = true,
            CreatedAt = now,
            UpdatedAt = now
        });
        await _db.SaveChangesAsync(cancellationToken);
    }
}
