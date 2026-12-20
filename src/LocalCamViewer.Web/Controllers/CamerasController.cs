using LocalCamViewer.Core;
using LocalCamViewer.Core.Models;
using LocalCamViewer.Web.Data;
using LocalCamViewer.Web.Services;
using LocalCamViewer.Web.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace LocalCamViewer.Web.Controllers;

public class CamerasController : Controller
{
    private readonly AppDbContext _db;
    private readonly CameraCatalog _catalog;
    private readonly Go2RtcSyncService _sync;
    private readonly CameraProbeService _probe;
    private readonly SnapshotService _snapshots;

    public CamerasController(
        AppDbContext db,
        CameraCatalog catalog,
        Go2RtcSyncService sync,
        CameraProbeService probe,
        SnapshotService snapshots)
    {
        _db = db;
        _catalog = catalog;
        _sync = sync;
        _probe = probe;
        _snapshots = snapshots;
    }

    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        var cameras = await _catalog.ListAsync(cancellationToken: cancellationToken);
        return View(cameras);
    }

    public IActionResult Create()
    {
        return View(new CameraFormModel { Enabled = true, SortOrder = 10 });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(CameraFormModel model, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var now = DateTime.UtcNow;
        var camera = new Camera { CreatedAt = now, UpdatedAt = now };
        model.ApplyTo(camera);
        _db.Cameras.Add(camera);
        await _db.SaveChangesAsync(cancellationToken);
        var sync = await _sync.SyncAsync(cancellationToken);
        TempData["Flash"] = $"Camera saved. {sync.Message}";
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Edit(int id, CancellationToken cancellationToken)
    {
        var camera = await _catalog.GetAsync(id, cancellationToken);
        if (camera is null)
        {
            return NotFound();
        }

        return View(CameraFormModel.FromCamera(camera));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, CameraFormModel model, CancellationToken cancellationToken)
    {
        if (id != model.Id)
        {
            return BadRequest();
        }

        var camera = await _db.Cameras.FirstOrDefaultAsync(c => c.Id == id, cancellationToken);
        if (camera is null)
        {
            return NotFound();
        }

        if (camera.IsDemo)
        {
            model.PrimaryRtspUrl = camera.PrimaryRtspUrl;
            model.SubstreamRtspUrl = camera.SubstreamRtspUrl;
            model.IsDemo = true;
        }

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        model.ApplyTo(camera);
        await _db.SaveChangesAsync(cancellationToken);
        var sync = await _sync.SyncAsync(cancellationToken);
        TempData["Flash"] = $"Camera updated. {sync.Message}";
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken)
    {
        var camera = await _catalog.GetAsync(id, cancellationToken);
        return camera is null ? NotFound() : View(camera);
    }

    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id, CancellationToken cancellationToken)
    {
        var camera = await _db.Cameras.FirstOrDefaultAsync(c => c.Id == id, cancellationToken);
        if (camera is null)
        {
            return NotFound();
        }

        _db.Cameras.Remove(camera);
        await _db.SaveChangesAsync(cancellationToken);
        var sync = await _sync.SyncAsync(cancellationToken);
        TempData["Flash"] = $"Camera deleted. {sync.Message}";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Test(int id, CancellationToken cancellationToken)
    {
        var camera = await _catalog.GetAsync(id, cancellationToken);
        if (camera is null)
        {
            return NotFound();
        }

        var result = await _probe.TestAsync(camera, cancellationToken);
        TempData["Flash"] = $"{camera.Name}: {result.Message}";
        TempData["FlashKind"] = result.Success ? "success" : "danger";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> TestForm(CameraFormModel model, CancellationToken cancellationToken)
    {
        var camera = new Camera();
        model.ApplyTo(camera);
        var result = await _probe.TestAsync(camera, cancellationToken);
        return Json(new { success = result.Success, message = RtspUrlMasker.MaskAll(result.Message) });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Snapshot(int id, CancellationToken cancellationToken)
    {
        var camera = await _catalog.GetAsync(id, cancellationToken);
        if (camera is null)
        {
            return NotFound();
        }

        var result = await _snapshots.CaptureAsync(camera, cancellationToken: cancellationToken);
        if (Request.Headers.Accept.ToString().Contains("application/json", StringComparison.OrdinalIgnoreCase) ||
            string.Equals(Request.Headers["X-Requested-With"], "XMLHttpRequest", StringComparison.OrdinalIgnoreCase))
        {
            return Json(new { success = result.Success, message = result.Message, fileName = result.FileName });
        }

        TempData["Flash"] = result.Message;
        TempData["FlashKind"] = result.Success ? "success" : "danger";
        return Redirect(Request.Headers.Referer.ToString() is { Length: > 0 } referer ? referer : "/");
    }
}
