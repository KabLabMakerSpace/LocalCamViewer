using System.ComponentModel.DataAnnotations;
using LocalCamViewer.Core.Models;

namespace LocalCamViewer.Web.ViewModels;

public class CameraFormModel
{
    public int Id { get; set; }

    [Required, StringLength(120)]
    public string Name { get; set; } = string.Empty;

    [StringLength(120)]
    [Display(Name = "Group / location")]
    public string? Group { get; set; }

    [Required, StringLength(500)]
    [Display(Name = "Primary RTSP URL")]
    public string PrimaryRtspUrl { get; set; } = string.Empty;

    [StringLength(500)]
    [Display(Name = "Substream RTSP URL")]
    public string? SubstreamRtspUrl { get; set; }

    [StringLength(500)]
    [Display(Name = "Snapshot URL")]
    public string? SnapshotUrl { get; set; }

    public bool Enabled { get; set; } = true;

    [Display(Name = "Sort order")]
    public int SortOrder { get; set; }

    public bool IsDemo { get; set; }

    public static CameraFormModel FromCamera(Camera camera) => new()
    {
        Id = camera.Id,
        Name = camera.Name,
        Group = camera.Group,
        PrimaryRtspUrl = camera.PrimaryRtspUrl,
        SubstreamRtspUrl = camera.SubstreamRtspUrl,
        SnapshotUrl = camera.SnapshotUrl,
        Enabled = camera.Enabled,
        SortOrder = camera.SortOrder,
        IsDemo = camera.IsDemo
    };

    public void ApplyTo(Camera camera)
    {
        camera.Name = Name.Trim();
        camera.Group = Group?.Trim() ?? string.Empty;
        camera.PrimaryRtspUrl = PrimaryRtspUrl.Trim();
        camera.SubstreamRtspUrl = string.IsNullOrWhiteSpace(SubstreamRtspUrl) ? null : SubstreamRtspUrl.Trim();
        camera.SnapshotUrl = string.IsNullOrWhiteSpace(SnapshotUrl) ? null : SnapshotUrl.Trim();
        camera.Enabled = Enabled;
        camera.SortOrder = SortOrder;
        camera.UpdatedAt = DateTime.UtcNow;
    }
}
