using LocalCamViewer.Core;

namespace LocalCamViewer.Tests;

public class RtspUrlMaskerTests
{
    [Theory]
    [InlineData("rtsp://thingino:secret@192.168.1.50:554/ch0", "rtsp://thingino:****@192.168.1.50:554/ch0")]
    [InlineData("rtsp://user:p@ss@10.0.0.8/live", "rtsp://user:****@10.0.0.8/live")]
    [InlineData("http://admin:hunter2@192.168.1.50/cgi-bin/snapshot.cgi", "http://admin:****@192.168.1.50/cgi-bin/snapshot.cgi")]
    [InlineData("rtsp://192.168.1.50:554/ch0", "rtsp://192.168.1.50:554/ch0")]
    [InlineData("", "")]
    public void Mask_hides_embedded_passwords(string input, string expected)
    {
        Assert.Equal(expected, RtspUrlMasker.Mask(input));
    }

    [Fact]
    public void MaskAll_masks_passwords_inside_log_text()
    {
        var text = "Probe failed for rtsp://cam:s3cret@192.168.0.20:554/ch0 after timeout";
        var masked = RtspUrlMasker.MaskAll(text);
        Assert.DoesNotContain("s3cret", masked);
        Assert.Contains("rtsp://cam:****@192.168.0.20:554/ch0", masked);
    }
}
