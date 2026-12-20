namespace LocalCamViewer.Core;

public static class CameraPresets
{
    public const string ThinginoMainTemplate = "rtsp://user:pass@{ip}:554/ch0";
    public const string ThinginoSubTemplate = "rtsp://user:pass@{ip}:554/ch1";
    public const string WyzeOfficialTemplate = "rtsp://user:pass@{ip}/live";

    public static string ThinginoMain(string ip, string user = "user", string password = "pass") =>
        $"rtsp://{Uri.EscapeDataString(user)}:{Uri.EscapeDataString(password)}@{ip}:554/ch0";

    public static string ThinginoSub(string ip, string user = "user", string password = "pass") =>
        $"rtsp://{Uri.EscapeDataString(user)}:{Uri.EscapeDataString(password)}@{ip}:554/ch1";

    public static string WyzeOfficial(string ip, string user = "user", string password = "pass") =>
        $"rtsp://{Uri.EscapeDataString(user)}:{Uri.EscapeDataString(password)}@{ip}/live";
}
