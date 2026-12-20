using LocalCamViewer.Core.Models;
using LocalCamViewer.Web.Data;
using Microsoft.EntityFrameworkCore;

namespace LocalCamViewer.Web.Services;

public class CameraCatalog
{
    private readonly AppDbContext _db;
    private readonly SettingsService _settings;

    public CameraCatalog(AppDbContext db, SettingsService settings)
    {
        _db = db;
        _settings = settings;
    }

    public async Task<List<Camera>> ListAsync(bool enabledOnly = false, string? group = null, CancellationToken cancellationToken = default)
    {
        var demoEnabled = await _settings.GetDemoModeEnabledAsync(cancellationToken);
        var query = _db.Cameras.AsNoTracking().AsQueryable();
        if (!demoEnabled)
        {
            query = query.Where(c => !c.IsDemo);
        }

        if (enabledOnly)
        {
            query = query.Where(c => c.Enabled);
        }

        if (!string.IsNullOrWhiteSpace(group))
        {
            query = query.Where(c => c.Group == group);
        }

        return await query.OrderBy(c => c.SortOrder).ThenBy(c => c.Name).ToListAsync(cancellationToken);
    }

    public async Task<Camera?> GetAsync(int id, CancellationToken cancellationToken = default)
    {
        var camera = await _db.Cameras.FirstOrDefaultAsync(c => c.Id == id, cancellationToken);
        if (camera is { IsDemo: true } && !await _settings.GetDemoModeEnabledAsync(cancellationToken))
        {
            return null;
        }

        return camera;
    }

    public async Task<List<string>> GroupsAsync(CancellationToken cancellationToken = default)
    {
        var cameras = await ListAsync(cancellationToken: cancellationToken);
        return cameras.Select(c => c.Group).Where(g => !string.IsNullOrWhiteSpace(g)).Distinct().OrderBy(g => g).ToList();
    }
}
