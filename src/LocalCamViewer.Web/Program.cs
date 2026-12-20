using LocalCamViewer.Web.Data;
using LocalCamViewer.Web.Options;
using LocalCamViewer.Web.Services;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.Configure<LocalCamOptions>(builder.Configuration.GetSection(LocalCamOptions.SectionName));

builder.Services.AddDbContext<AppDbContext>((sp, options) =>
{
    var env = sp.GetRequiredService<IHostEnvironment>();
    var localCam = sp.GetRequiredService<Microsoft.Extensions.Options.IOptions<LocalCamOptions>>().Value;
    var databasePath = Path.IsPathRooted(localCam.DatabasePath)
        ? localCam.DatabasePath
        : Path.Combine(env.ContentRootPath, localCam.DatabasePath);
    Directory.CreateDirectory(Path.GetDirectoryName(databasePath)!);
    options.UseSqlite($"Data Source={databasePath}");
});

builder.Services.AddHttpClient("go2rtc", client => client.Timeout = TimeSpan.FromSeconds(8));
builder.Services.AddHttpClient("go2rtc-proxy", client => client.Timeout = Timeout.InfiniteTimeSpan);
builder.Services.AddHttpClient("snapshots", client => client.Timeout = TimeSpan.FromSeconds(8));

builder.Services.AddSingleton<PathResolver>();
builder.Services.AddSingleton<FfmpegService>();
builder.Services.AddSingleton<DemoStreamService>();
builder.Services.AddSingleton<RecordingService>();
// RecordingService is a singleton so active ffmpeg processes survive across requests.
builder.Services.AddScoped<SettingsService>();
builder.Services.AddScoped<Go2RtcClient>();
builder.Services.AddScoped<Go2RtcSyncService>();
builder.Services.AddScoped<CameraCatalog>();
builder.Services.AddScoped<CameraProbeService>();
builder.Services.AddScoped<SnapshotService>();
builder.Services.AddScoped<MediaLibraryService>();
builder.Services.AddHostedService<StartupSyncHostedService>();

builder.Services.AddControllersWithViews();

var app = builder.Build();

await DbInitializer.InitializeAsync(app.Services);

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
}

app.UseStaticFiles();
app.UseRouting();
app.UseWebSockets();
app.UseMiddleware<Go2RtcProxyMiddleware>();
app.UseAuthorization();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.Run();

public partial class Program;
