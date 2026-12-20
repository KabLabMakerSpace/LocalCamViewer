using LocalCamViewer.Core.Models;
using LocalCamViewer.Web.Data;
using Microsoft.EntityFrameworkCore;

namespace LocalCamViewer.Tests;

public class CameraPersistenceTests
{
    [Fact]
    public async Task Sqlite_round_trips_camera_fields()
    {
        var dbPath = Path.Combine(Path.GetTempPath(), $"lcv-{Guid.NewGuid():N}.db");
        try
        {
            var options = new DbContextOptionsBuilder<AppDbContext>()
                .UseSqlite($"Data Source={dbPath}")
                .Options;

            await using (var db = new AppDbContext(options))
            {
                await db.Database.EnsureCreatedAsync();
                db.Cameras.Add(new Camera
                {
                    Name = "Garage",
                    Group = "Shop",
                    PrimaryRtspUrl = "rtsp://user:pass@192.168.1.40:554/ch0",
                    SubstreamRtspUrl = "rtsp://user:pass@192.168.1.40:554/ch1",
                    SnapshotUrl = "http://192.168.1.40/snap.jpg",
                    Enabled = true,
                    SortOrder = 5,
                    CreatedAt = DateTime.UtcNow,
                    UpdatedAt = DateTime.UtcNow
                });
                await db.SaveChangesAsync();
            }

            await using (var db = new AppDbContext(options))
            {
                var camera = await db.Cameras.SingleAsync();
                Assert.Equal("Garage", camera.Name);
                Assert.Equal("Shop", camera.Group);
                Assert.Equal("rtsp://user:pass@192.168.1.40:554/ch0", camera.PrimaryRtspUrl);
                Assert.Equal("rtsp://user:pass@192.168.1.40:554/ch1", camera.SubstreamRtspUrl);
                Assert.Equal("http://192.168.1.40/snap.jpg", camera.SnapshotUrl);
                Assert.True(camera.Enabled);
                Assert.Equal(5, camera.SortOrder);
            }
        }
        finally
        {
            if (File.Exists(dbPath))
            {
                File.Delete(dbPath);
            }
        }
    }
}
