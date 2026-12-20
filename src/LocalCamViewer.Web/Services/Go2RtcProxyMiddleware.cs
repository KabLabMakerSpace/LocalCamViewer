using System.Net.WebSockets;

namespace LocalCamViewer.Web.Services;

public class Go2RtcProxyMiddleware
{
    private readonly RequestDelegate _next;
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly ILogger<Go2RtcProxyMiddleware> _logger;

    public Go2RtcProxyMiddleware(RequestDelegate next, IHttpClientFactory httpClientFactory, ILogger<Go2RtcProxyMiddleware> logger)
    {
        _next = next;
        _httpClientFactory = httpClientFactory;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context, SettingsService settings)
    {
        if (!context.Request.Path.StartsWithSegments("/go2rtc", out var remaining))
        {
            await _next(context);
            return;
        }

        var baseUrl = await settings.GetGo2RtcBaseUrlAsync(context.RequestAborted);
        var target = $"{baseUrl}{remaining}{context.Request.QueryString}";

        if (context.WebSockets.IsWebSocketRequest)
        {
            await ProxyWebSocketAsync(context, target);
            return;
        }

        try
        {
            var client = _httpClientFactory.CreateClient("go2rtc-proxy");
            using var request = new HttpRequestMessage(new HttpMethod(context.Request.Method), target);
            if (context.Request.ContentLength > 0 || context.Request.Headers.ContainsKey("Transfer-Encoding"))
            {
                request.Content = new StreamContent(context.Request.Body);
                if (!string.IsNullOrWhiteSpace(context.Request.ContentType))
                {
                    request.Content.Headers.TryAddWithoutValidation("Content-Type", context.Request.ContentType);
                }
            }

            using var response = await client.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, context.RequestAborted);
            context.Response.StatusCode = (int)response.StatusCode;
            foreach (var header in response.Headers)
            {
                context.Response.Headers[header.Key] = header.Value.ToArray();
            }

            foreach (var header in response.Content.Headers)
            {
                context.Response.Headers[header.Key] = header.Value.ToArray();
            }

            context.Response.Headers.Remove("transfer-encoding");
            await response.Content.CopyToAsync(context.Response.Body, context.RequestAborted);
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
        {
            _logger.LogDebug(ex, "go2rtc proxy failed for {Target}", target);
            if (!context.Response.HasStarted)
            {
                context.Response.StatusCode = StatusCodes.Status502BadGateway;
                await context.Response.WriteAsync("go2rtc is offline.", context.RequestAborted);
            }
        }
    }

    private async Task ProxyWebSocketAsync(HttpContext context, string httpTarget)
    {
        var wsTarget = httpTarget.StartsWith("https", StringComparison.OrdinalIgnoreCase)
            ? "wss" + httpTarget[5..]
            : "ws" + httpTarget[4..];

        using var serverSocket = await context.WebSockets.AcceptWebSocketAsync();
        using var clientSocket = new ClientWebSocket();
        try
        {
            await clientSocket.ConnectAsync(new Uri(wsTarget), context.RequestAborted);
        }
        catch (Exception ex)
        {
            _logger.LogDebug(ex, "Unable to open go2rtc websocket {Target}", wsTarget);
            await serverSocket.CloseAsync(WebSocketCloseStatus.EndpointUnavailable, "go2rtc offline", CancellationToken.None);
            return;
        }

        var pump1 = PumpAsync(serverSocket, clientSocket, context.RequestAborted);
        var pump2 = PumpAsync(clientSocket, serverSocket, context.RequestAborted);
        await Task.WhenAny(pump1, pump2);
    }

    private static async Task PumpAsync(WebSocket source, WebSocket destination, CancellationToken cancellationToken)
    {
        var buffer = new byte[16 * 1024];
        while (source.State == WebSocketState.Open && destination.State == WebSocketState.Open && !cancellationToken.IsCancellationRequested)
        {
            var result = await source.ReceiveAsync(buffer, cancellationToken);
            if (result.MessageType == WebSocketMessageType.Close)
            {
                await destination.CloseAsync(WebSocketCloseStatus.NormalClosure, "closed", CancellationToken.None);
                break;
            }

            await destination.SendAsync(buffer.AsMemory(0, result.Count), result.MessageType, result.EndOfMessage, cancellationToken);
        }
    }
}
