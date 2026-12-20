using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;

namespace LocalCamViewer.Tests;

public class LocalCamViewerFactory : WebApplicationFactory<Program>
{
    private readonly string _root = Path.Combine(Path.GetTempPath(), "lcv-tests", Guid.NewGuid().ToString("N"));

    public string DatabasePath => Path.Combine(_root, "localcamviewer.db");
    public string MediaRoot => Path.Combine(_root, "media");

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        Directory.CreateDirectory(_root);
        builder.UseEnvironment("Testing");
        builder.UseSetting("LocalCam:DatabasePath", DatabasePath);
        builder.UseSetting("LocalCam:MediaRoot", MediaRoot);
        builder.UseSetting("LocalCam:Go2RtcBaseUrl", "http://127.0.0.1:1984");
        builder.UseSetting("LocalCam:SeedDemoCamera", "true");
        builder.ConfigureAppConfiguration((_, config) =>
        {
            config.AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["LocalCam:DatabasePath"] = DatabasePath,
                ["LocalCam:MediaRoot"] = MediaRoot,
                ["LocalCam:Go2RtcBaseUrl"] = "http://127.0.0.1:1984",
                ["LocalCam:SeedDemoCamera"] = "true"
            });
        });
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        try
        {
            if (Directory.Exists(_root))
            {
                Directory.Delete(_root, recursive: true);
            }
        }
        catch
        {
            // temp cleanup is best-effort
        }
    }
}
