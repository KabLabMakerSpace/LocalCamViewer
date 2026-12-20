using LocalCamViewer.Core.Models;
using LocalCamViewer.Web.Services;

namespace LocalCamViewer.Web.ViewModels;

public class DashboardViewModel
{
    public IReadOnlyList<Camera> Cameras { get; set; } = [];

    public IReadOnlyList<string> Groups { get; set; } = [];

    public string? SelectedGroup { get; set; }

    public int Columns { get; set; } = 2;

    public Go2RtcStatus Go2Rtc { get; set; } = new(false, "http://localhost:1984", "Unknown");

    public bool FfmpegAvailable { get; set; }

    public bool DemoModeEnabled { get; set; }
}
