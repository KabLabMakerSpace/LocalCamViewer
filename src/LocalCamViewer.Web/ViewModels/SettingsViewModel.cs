using System.ComponentModel.DataAnnotations;

namespace LocalCamViewer.Web.ViewModels;

public class SettingsViewModel
{
    [Required]
    [Display(Name = "go2rtc base URL")]
    public string Go2RtcBaseUrl { get; set; } = "http://localhost:1984";

    [Required]
    [Display(Name = "Snapshots and recordings folder")]
    public string MediaRoot { get; set; } = string.Empty;

    [Display(Name = "Enable demo/test camera")]
    public bool DemoModeEnabled { get; set; } = true;

    public bool Go2RtcOnline { get; set; }

    public string Go2RtcMessage { get; set; } = string.Empty;

    public bool FfmpegAvailable { get; set; }

    public string DatabasePath { get; set; } = string.Empty;

    public string? SyncMessage { get; set; }
}
