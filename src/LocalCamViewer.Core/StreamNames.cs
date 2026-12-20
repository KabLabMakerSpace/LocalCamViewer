namespace LocalCamViewer.Core;

public static class StreamNames
{
    public const string Demo = "demo";

    public static string Main(int cameraId) => $"cam-{cameraId}";

    public static string Sub(int cameraId) => $"cam-{cameraId}-sub";

    public static string ForCamera(int cameraId, bool substream) =>
        substream ? Sub(cameraId) : Main(cameraId);
}
