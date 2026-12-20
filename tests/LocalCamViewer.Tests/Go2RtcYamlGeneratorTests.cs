using LocalCamViewer.Core;
using LocalCamViewer.Core.Models;

namespace LocalCamViewer.Tests;

public class Go2RtcYamlGeneratorTests
{
    [Fact]
    public void Generate_includes_enabled_camera_streams_and_demo()
    {
        var cameras = new[]
        {
            new Camera
            {
                Id = 2,
                Name = "Porch",
                Enabled = true,
                PrimaryRtspUrl = "rtsp://user:pass@192.168.1.50:554/ch0",
                SubstreamRtspUrl = "rtsp://user:pass@192.168.1.50:554/ch1",
                SortOrder = 1
            },
            new Camera
            {
                Id = 3,
                Name = "Disabled",
                Enabled = false,
                PrimaryRtspUrl = "rtsp://user:pass@192.168.1.51:554/ch0"
            }
        };

        var yaml = Go2RtcYamlGenerator.Generate(cameras, includeDemoStream: true);

        Assert.Contains("cam-2:", yaml);
        Assert.Contains("cam-2-sub:", yaml);
        Assert.Contains("rtsp://user:pass@192.168.1.50:554/ch0", yaml);
        Assert.Contains("demo:", yaml);
        Assert.DoesNotContain("cam-3:", yaml);
    }

    [Fact]
    public void StreamMap_skips_demo_camera_records_and_disabled_units()
    {
        var cameras = new[]
        {
            new Camera { Id = 1, IsDemo = true, Enabled = true, PrimaryRtspUrl = "demo://local/test-pattern" },
            new Camera { Id = 4, Enabled = true, PrimaryRtspUrl = "rtsp://192.168.1.60:554/ch0" }
        };

        var map = Go2RtcYamlGenerator.StreamMap(cameras, includeDemoStream: false);

        Assert.False(map.ContainsKey("demo"));
        Assert.Equal("rtsp://192.168.1.60:554/ch0", map["cam-4"]);
        Assert.False(map.ContainsKey("cam-1"));
    }
}
