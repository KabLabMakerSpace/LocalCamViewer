using LocalCamViewer.Core;
using LocalCamViewer.Core.Models;
using LocalCamViewer.Web.Options;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace LocalCamViewer.Web.Data;

public static class DbInitializer
{
    public static async Task InitializeAsync(IServiceProvider services, CancellationToken cancellationToken = default)
    {
        using var scope = services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var options = scope.ServiceProvider.GetRequiredService<IOptions<LocalCamOptions>>().Value;
        var env = scope.ServiceProvider.GetRequiredService<IHostEnvironment>();
        var logger = scope.ServiceProvider.GetRequiredService<ILoggerFactory>().CreateLogger("DbInitializer");

        var dbPath = Path.IsPathRooted(options.DatabasePath)
            ? options.DatabasePath
            : Path.Combine(env.ContentRootPath, options.DatabasePath);
        Directory.CreateDirectory(Path.GetDirectoryName(dbPath)!);

        var mediaRoot = Path.IsPathRooted(options.MediaRoot)
            ? options.MediaRoot
            : Path.Combine(env.ContentRootPath, options.MediaRoot);
        Directory.CreateDirectory(Path.Combine(mediaRoot, "snapshots"));
        Directory.CreateDirectory(Path.Combine(mediaRoot, "clips"));

        await db.Database.MigrateAsync(cancellationToken);

        await EnsureSettingAsync(db, SettingKeys.Go2RtcBaseUrl, options.Go2RtcBaseUrl, cancellationToken);
        await EnsureSettingAsync(db, SettingKeys.MediaRoot, mediaRoot, cancellationToken);
        await EnsureSettingAsync(db, SettingKeys.DemoModeEnabled, options.SeedDemoCamera ? "true" : "false", cancellationToken);
        await EnsureSettingAsync(db, SettingKeys.GridColumns, "2", cancellationToken);

        if (options.SeedDemoCamera && !await db.Cameras.AnyAsync(c => c.IsDemo, cancellationToken))
        {
            var now = DateTime.UtcNow;
            db.Cameras.Add(new Camera
            {
                Name = "Demo Test Pattern",
                Group = "Demo",
                PrimaryRtspUrl = "demo://local/test-pattern",
                SubstreamRtspUrl = "demo://local/test-pattern-sub",
                SnapshotUrl = null,
                Enabled = true,
                SortOrder = 0,
                IsDemo = true,
                CreatedAt = now,
                UpdatedAt = now
            });
            await db.SaveChangesAsync(cancellationToken);
            logger.LogInformation("Seeded built-in demo camera for offline UI verification.");
        }
    }

    private static async Task EnsureSettingAsync(AppDbContext db, string key, string value, CancellationToken cancellationToken)
    {
        if (!await db.Settings.AnyAsync(s => s.Key == key, cancellationToken))
        {
            db.Settings.Add(new AppSetting { Key = key, Value = value });
            await db.SaveChangesAsync(cancellationToken);
        }
    }
}
