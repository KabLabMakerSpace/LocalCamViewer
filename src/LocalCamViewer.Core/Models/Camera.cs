namespace LocalCamViewer.Core.Models;

public class Camera
{
    public int Id { get; set; }

    public string Name { get; set; } = string.Empty;

    public string Group { get; set; } = string.Empty;

    public string PrimaryRtspUrl { get; set; } = string.Empty;

    public string? SubstreamRtspUrl { get; set; }

    public string? SnapshotUrl { get; set; }

    public bool Enabled { get; set; } = true;

    public int SortOrder { get; set; }

    public bool IsDemo { get; set; }

    public DateTime CreatedAt { get; set; }

    public DateTime UpdatedAt { get; set; }
}
