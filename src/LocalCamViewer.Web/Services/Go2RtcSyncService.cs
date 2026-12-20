using LocalCamViewer.Core;
using LocalCamViewer.Core.Models;
using LocalCamViewer.Web.Data;
using Microsoft.EntityFrameworkCore;

namespace LocalCamViewer.Web.Services;

public class Go2RtcSyncService
{
    private readonly AppDbContext _db;
    private readonly SettingsService _settings;
    private readonly PathResolver _paths;
    private readonly Go2RtcClient _client;
    private readonly ILogger<Go2RtcSyncService> _logger;

    public Go2RtcSyncService(
        AppDbContext db,
        SettingsService settings,
        PathResolver paths,
        Go2RtcClient client,
        ILogger<Go2RtcSyncService> logger)
    {
        _db = db;
        _settings = settings;
        _paths = paths;
        _client = client;
        _logger = logger;
    }

    public async Task<Go2RtcSyncResult> SyncAsync(CancellationToken cancellationToken = default)
    {
        var cameras = await _db.Cameras.AsNoTracking().ToListAsync(cancellationToken);
        var demoEnabled = await _settings.GetDemoModeEnabledAsync(cancellationToken);
        var yaml = Go2RtcYamlGenerator.Generate(cameras, demoEnabled);
        Directory.CreateDirectory(Path.GetDirectoryName(_paths.Go2RtcYamlPath)!);
        await File.WriteAllTextAsync(_paths.Go2RtcYamlPath, yaml, cancellationToken);

        var status = await _client.GetStatusAsync(cancellationToken);
        if (!status.Online)
        {
            return new Go2RtcSyncResult(false, yaml, "go2rtc is offline. Camera changes were saved locally and will sync when it comes back.");
        }

        try
        {
            var desired = Go2RtcYamlGenerator.StreamMap(cameras, demoEnabled);
            IReadOnlyCollection<string> existing;
            try
            {
                existing = await _client.ListStreamsAsync(cancellationToken);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Unable to list go2rtc streams; writing YAML only.");
                return new Go2RtcSyncResult(true, yaml, "Wrote go2rtc.yaml. Live API listing failed; restart go2rtc if streams do not appear.");
            }

            foreach (var (name, source) in desired)
            {
                await _client.UpsertStreamAsync(name, source, cancellationToken);
            }

            foreach (var name in existing.Where(n => n.StartsWith("cam-", StringComparison.OrdinalIgnoreCase) || n.Equals(StreamNames.Demo, StringComparison.OrdinalIgnoreCase)))
            {
                if (!desired.ContainsKey(name))
                {
                    await _client.DeleteStreamAsync(name, cancellationToken);
                }
            }

            return new Go2RtcSyncResult(true, yaml, $"Synced {desired.Count} stream(s) to go2rtc.");
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "go2rtc sync failed");
            return new Go2RtcSyncResult(false, yaml, $"Saved locally, but go2rtc sync failed: {RtspUrlMasker.MaskAll(ex.Message)}");
        }
    }
}

public record Go2RtcSyncResult(bool Online, string Yaml, string Message);
