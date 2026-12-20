namespace LocalCamViewer.Web.Options;

public class LocalCamOptions
{
    public const string SectionName = "LocalCam";

    public string Go2RtcBaseUrl { get; set; } = "http://localhost:1984";

    public string DatabasePath { get; set; } = "App_Data/localcamviewer.db";

    public string MediaRoot { get; set; } = "App_Data/media";

    public bool SeedDemoCamera { get; set; } = true;
}
