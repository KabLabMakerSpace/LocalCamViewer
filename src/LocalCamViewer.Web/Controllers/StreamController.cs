using LocalCamViewer.Core;
using LocalCamViewer.Web.Services;
using Microsoft.AspNetCore.Mvc;

namespace LocalCamViewer.Web.Controllers;

public class StreamController : Controller
{
    private readonly CameraCatalog _catalog;
    private readonly DemoStreamService _demo;
    private readonly Go2RtcClient _go2rtc;
    private readonly CameraProbeService _probe;

    public StreamController(CameraCatalog catalog, DemoStreamService demo, Go2RtcClient go2rtc, CameraProbeService probe)
    {
        _catalog = catalog;
        _demo = demo;
        _go2rtc = go2rtc;
        _probe = probe;
    }

    [HttpGet("/stream/{id:int}/mjpeg")]
    public async Task Mjpeg(int id, string stream = "main", CancellationToken cancellationToken = default)
    {
        var camera = await _catalog.GetAsync(id, cancellationToken);
        if (camera is null)
        {
            Response.StatusCode = StatusCodes.Status404NotFound;
            return;
        }

        var substream = string.Equals(stream, "sub", StringComparison.OrdinalIgnoreCase);
        if (camera.IsDemo)
        {
            Response.ContentType = "multipart/x-mixed-replace; boundary=frame";
            await _demo.WriteMjpegAsync(Response.Body, substream, cancellationToken);
            return;
        }

        var name = StreamNames.ForCamera(camera.Id, substream);
        try
        {
            using var upstream = await _go2rtc.GetStreamResponseAsync($"/api/stream.mjpeg?src={Uri.EscapeDataString(name)}", cancellationToken);
            if (!upstream.IsSuccessStatusCode)
            {
                Response.StatusCode = StatusCodes.Status502BadGateway;
                await Response.WriteAsync("Stream unavailable. Check go2rtc and the camera.", cancellationToken);
                return;
            }

            Response.ContentType = upstream.Content.Headers.ContentType?.ToString() ?? "multipart/x-mixed-replace; boundary=frame";
            await upstream.Content.CopyToAsync(Response.Body, cancellationToken);
        }
        catch (OperationCanceledException)
        {
            // browser closed the player
        }
        catch (Exception)
        {
            if (!Response.HasStarted)
            {
                Response.StatusCode = StatusCodes.Status502BadGateway;
                await Response.WriteAsync("go2rtc is offline.", cancellationToken);
            }
        }
    }

    [HttpGet("/stream/{id:int}/jpeg")]
    public async Task<IActionResult> Jpeg(int id, string stream = "main", CancellationToken cancellationToken = default)
    {
        var camera = await _catalog.GetAsync(id, cancellationToken);
        if (camera is null)
        {
            return NotFound();
        }

        var substream = string.Equals(stream, "sub", StringComparison.OrdinalIgnoreCase);
        if (camera.IsDemo)
        {
            var jpeg = _demo.RenderJpeg(substream ? 640 : 1280, substream ? 360 : 720, substream);
            return File(jpeg, "image/jpeg");
        }

        var bytes = await _go2rtc.GetJpegAsync(StreamNames.ForCamera(camera.Id, substream), cancellationToken);
        return bytes is null ? NotFound() : File(bytes, "image/jpeg");
    }

    [HttpGet("/stream/{id:int}/mp4")]
    public async Task Mp4(int id, string stream = "main", CancellationToken cancellationToken = default)
    {
        var camera = await _catalog.GetAsync(id, cancellationToken);
        if (camera is null || camera.IsDemo)
        {
            Response.StatusCode = StatusCodes.Status404NotFound;
            return;
        }

        var name = StreamNames.ForCamera(camera.Id, string.Equals(stream, "sub", StringComparison.OrdinalIgnoreCase));
        try
        {
            using var upstream = await _go2rtc.GetStreamResponseAsync($"/api/stream.mp4?src={Uri.EscapeDataString(name)}", cancellationToken);
            Response.StatusCode = (int)upstream.StatusCode;
            Response.ContentType = upstream.Content.Headers.ContentType?.ToString() ?? "video/mp4";
            await upstream.Content.CopyToAsync(Response.Body, cancellationToken);
        }
        catch (OperationCanceledException)
        {
        }
        catch (Exception)
        {
            if (!Response.HasStarted)
            {
                Response.StatusCode = StatusCodes.Status502BadGateway;
            }
        }
    }

    [HttpGet("/status/summary")]
    public async Task<IActionResult> Summary(CancellationToken cancellationToken)
    {
        var cameras = await _catalog.ListAsync(enabledOnly: true, cancellationToken: cancellationToken);
        var statuses = await Task.WhenAll(cameras.Select(async camera => new
        {
            id = camera.Id,
            online = await _probe.IsOnlineAsync(camera, cancellationToken)
        }));

        var go2rtc = await _go2rtc.GetStatusAsync(cancellationToken);
        return Json(new { go2rtcOnline = go2rtc.Online, cameras = statuses });
    }
}
