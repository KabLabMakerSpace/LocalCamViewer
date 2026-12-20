using LocalCamViewer.Web.Services;
using LocalCamViewer.Web.ViewModels;
using Microsoft.AspNetCore.Mvc;

namespace LocalCamViewer.Web.Controllers;

public class HomeController : Controller
{
    private readonly CameraCatalog _catalog;
    private readonly SettingsService _settings;
    private readonly Go2RtcClient _go2rtc;
    private readonly FfmpegService _ffmpeg;

    public HomeController(CameraCatalog catalog, SettingsService settings, Go2RtcClient go2rtc, FfmpegService ffmpeg)
    {
        _catalog = catalog;
        _settings = settings;
        _go2rtc = go2rtc;
        _ffmpeg = ffmpeg;
    }

    public async Task<IActionResult> Index(string? group, int? columns, CancellationToken cancellationToken)
    {
        if (columns is >= 1 and <= 4)
        {
            await _settings.SetAsync(LocalCamViewer.Core.SettingKeys.GridColumns, columns.Value.ToString(), cancellationToken);
        }

        var model = new DashboardViewModel
        {
            Cameras = await _catalog.ListAsync(enabledOnly: true, group, cancellationToken),
            Groups = await _catalog.GroupsAsync(cancellationToken),
            SelectedGroup = group,
            Columns = columns is >= 1 and <= 4 ? columns.Value : await _settings.GetGridColumnsAsync(cancellationToken),
            Go2Rtc = await _go2rtc.GetStatusAsync(cancellationToken),
            FfmpegAvailable = _ffmpeg.IsAvailable,
            DemoModeEnabled = await _settings.GetDemoModeEnabledAsync(cancellationToken)
        };

        return View(model);
    }

    [HttpGet("/health")]
    public IActionResult Health() => Ok(new { status = "ok", app = "LocalCamViewer" });

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View("~/Views/Shared/Error.cshtml", new Models.ErrorViewModel { RequestId = HttpContext.TraceIdentifier });
    }
}
