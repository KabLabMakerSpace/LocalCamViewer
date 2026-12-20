using LocalCamViewer.Core;
using LocalCamViewer.Core.Models;
using LocalCamViewer.Web.Data;
using LocalCamViewer.Web.Options;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace LocalCamViewer.Web.Services;

public class SettingsService
{
    private readonly AppDbContext _db;
    private readonly PathResolver _paths;
    private readonly LocalCamOptions _options;

    public SettingsService(AppDbContext db, PathResolver paths, IOptions<LocalCamOptions> options)
    {
        _db = db;
        _paths = paths;
        _options = options.Value;
    }

    public async Task<string> GetAsync(string key, string fallback, CancellationToken cancellationToken = default)
    {
        var setting = await _db.Settings.AsNoTracking().FirstOrDefaultAsync(s => s.Key == key, cancellationToken);
        return string.IsNullOrWhiteSpace(setting?.Value) ? fallback : setting.Value;
    }

    public async Task SetAsync(string key, string value, CancellationToken cancellationToken = default)
    {
        var setting = await _db.Settings.FirstOrDefaultAsync(s => s.Key == key, cancellationToken);
        if (setting is null)
        {
            _db.Settings.Add(new AppSetting { Key = key, Value = value });
        }
        else
        {
            setting.Value = value;
        }

        await _db.SaveChangesAsync(cancellationToken);
    }

    public async Task<string> GetGo2RtcBaseUrlAsync(CancellationToken cancellationToken = default)
    {
        var value = await GetAsync(SettingKeys.Go2RtcBaseUrl, _options.Go2RtcBaseUrl, cancellationToken);
        return value.TrimEnd('/');
    }

    public async Task<string> GetMediaRootAsync(CancellationToken cancellationToken = default)
    {
        var value = await GetAsync(SettingKeys.MediaRoot, _paths.DefaultMediaRoot, cancellationToken);
        return _paths.Resolve(value);
    }

    public async Task<bool> GetDemoModeEnabledAsync(CancellationToken cancellationToken = default)
    {
        var value = await GetAsync(SettingKeys.DemoModeEnabled, "true", cancellationToken);
        return bool.TryParse(value, out var enabled) && enabled;
    }

    public async Task<int> GetGridColumnsAsync(CancellationToken cancellationToken = default)
    {
        var value = await GetAsync(SettingKeys.GridColumns, "2", cancellationToken);
        return int.TryParse(value, out var columns) ? Math.Clamp(columns, 1, 4) : 2;
    }

    public async Task<string> SnapshotsDirectoryAsync(CancellationToken cancellationToken = default)
    {
        var dir = Path.Combine(await GetMediaRootAsync(cancellationToken), "snapshots");
        Directory.CreateDirectory(dir);
        return dir;
    }

    public async Task<string> ClipsDirectoryAsync(CancellationToken cancellationToken = default)
    {
        var dir = Path.Combine(await GetMediaRootAsync(cancellationToken), "clips");
        Directory.CreateDirectory(dir);
        return dir;
    }
}
