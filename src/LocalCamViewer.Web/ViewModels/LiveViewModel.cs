using LocalCamViewer.Core.Models;
using LocalCamViewer.Web.Services;

namespace LocalCamViewer.Web.ViewModels;

public class LiveViewModel
{
    public Camera Camera { get; set; } = new();

    public bool UseSubstream { get; set; }

    public bool Go2RtcOnline { get; set; }

    public bool FfmpegAvailable { get; set; }

    public bool IsRecording { get; set; }

    public string StreamName { get; set; } = string.Empty;

    public string? Flash { get; set; }
}
