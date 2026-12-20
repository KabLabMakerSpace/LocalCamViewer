using LocalCamViewer.Web.Services;
using Microsoft.AspNetCore.Mvc;

namespace LocalCamViewer.Web.Controllers;

public class GalleryController : Controller
{
    private readonly MediaLibraryService _media;

    public GalleryController(MediaLibraryService media)
    {
        _media = media;
    }

    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        var items = await _media.ListAsync(cancellationToken);
        return View(items);
    }

    [HttpGet("/gallery/{kind}/{fileName}")]
    public async Task<IActionResult> ViewItem(string kind, string fileName, CancellationToken cancellationToken)
    {
        var item = await _media.FindAsync(NormalizeKind(kind), fileName, cancellationToken);
        if (item is null)
        {
            return NotFound();
        }

        return View("Details", item);
    }

    [HttpGet("/gallery/{kind}/{fileName}/download")]
    public async Task<IActionResult> Download(string kind, string fileName, CancellationToken cancellationToken)
    {
        var item = await _media.FindAsync(NormalizeKind(kind), fileName, cancellationToken);
        if (item is null)
        {
            return NotFound();
        }

        var contentType = item.Kind == "clip" ? "video/mp4" : "image/jpeg";
        return PhysicalFile(item.FullPath, contentType, item.FileName);
    }

    [HttpGet("/gallery/{kind}/{fileName}/raw")]
    public async Task<IActionResult> Raw(string kind, string fileName, CancellationToken cancellationToken)
    {
        var item = await _media.FindAsync(NormalizeKind(kind), fileName, cancellationToken);
        if (item is null)
        {
            return NotFound();
        }

        var contentType = item.Kind == "clip" ? "video/mp4" : "image/jpeg";
        return PhysicalFile(item.FullPath, contentType);
    }

    [HttpPost("/gallery/{kind}/{fileName}/delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(string kind, string fileName, CancellationToken cancellationToken)
    {
        await _media.DeleteAsync(NormalizeKind(kind), fileName, cancellationToken);
        TempData["Flash"] = $"Deleted {fileName}";
        return RedirectToAction(nameof(Index));
    }

    private static string NormalizeKind(string kind) =>
        string.Equals(kind, "clip", StringComparison.OrdinalIgnoreCase) ||
        string.Equals(kind, "clips", StringComparison.OrdinalIgnoreCase)
            ? "clip"
            : "snapshot";
}
