using System.Net;
using Microsoft.AspNetCore.Mvc.Testing;

namespace LocalCamViewer.Tests;

public class MvcEndpointTests : IClassFixture<LocalCamViewerFactory>
{
    private readonly LocalCamViewerFactory _factory;

    public MvcEndpointTests(LocalCamViewerFactory factory)
    {
        _factory = factory;
    }

    [Theory]
    [InlineData("/")]
    [InlineData("/Cameras")]
    [InlineData("/Cameras/Create")]
    [InlineData("/Gallery")]
    [InlineData("/Settings")]
    [InlineData("/health")]
    public async Task Get_endpoints_return_success(string path)
    {
        var client = _factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });
        var response = await client.GetAsync(path);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task Dashboard_shows_seeded_demo_camera_and_masks_nothing_secret()
    {
        var client = _factory.CreateClient();
        var html = await client.GetStringAsync("/");
        Assert.Contains("Demo Test Pattern", html);
        Assert.Contains("Live Grid", html);
        Assert.DoesNotContain("cdn.jsdelivr", html);
        Assert.DoesNotContain("fonts.googleapis", html);
    }

    [Fact]
    public async Task Demo_snapshot_endpoint_returns_jpeg()
    {
        var client = _factory.CreateClient();
        var dashboard = await client.GetStringAsync("/");
        Assert.Contains("/live/", dashboard);

        var cameras = await client.GetStringAsync("/Cameras");
        Assert.Contains("Demo Test Pattern", cameras);

        // Seeded demo camera is id 1 on a fresh database.
        var jpeg = await client.GetAsync("/stream/1/jpeg");
        Assert.Equal(HttpStatusCode.OK, jpeg.StatusCode);
        Assert.Equal("image/jpeg", jpeg.Content.Headers.ContentType?.MediaType);
        var bytes = await jpeg.Content.ReadAsByteArrayAsync();
        Assert.True(bytes.Length > 100);
    }

    [Fact]
    public async Task Create_camera_persists_and_masks_password_on_index()
    {
        var client = _factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = true });
        var createPage = await client.GetStringAsync("/Cameras/Create");
        var token = ExtractToken(createPage);

        var form = new Dictionary<string, string>
        {
            ["__RequestVerificationToken"] = token,
            ["Name"] = "Porch",
            ["Group"] = "Outside",
            ["PrimaryRtspUrl"] = "rtsp://thingino:supersecret@192.168.1.77:554/ch0",
            ["SubstreamRtspUrl"] = "rtsp://thingino:supersecret@192.168.1.77:554/ch1",
            ["Enabled"] = "true",
            ["SortOrder"] = "3"
        };

        var response = await client.PostAsync("/Cameras/Create", new FormUrlEncodedContent(form));
        response.EnsureSuccessStatusCode();
        var html = await response.Content.ReadAsStringAsync();
        Assert.Contains("Porch", html);
        Assert.Contains("rtsp://thingino:****@192.168.1.77:554/ch0", html);
        Assert.DoesNotContain("supersecret", html);
    }

    private static string ExtractToken(string html)
    {
        var nameIndex = html.IndexOf("name=\"__RequestVerificationToken\"", StringComparison.Ordinal);
        Assert.True(nameIndex >= 0, "Anti-forgery token was not rendered.");
        var valueMarker = "value=\"";
        var start = html.IndexOf(valueMarker, nameIndex, StringComparison.Ordinal);
        Assert.True(start >= 0);
        start += valueMarker.Length;
        var end = html.IndexOf('"', start);
        return html[start..end];
    }
}
