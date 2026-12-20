using System.Net.Http.Headers;
using System.Text.Json;
using LocalCamViewer.Core;

namespace LocalCamViewer.Web.Services;

public class Go2RtcClient
{
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly SettingsService _settings;
    private readonly ILogger<Go2RtcClient> _logger;

    public Go2RtcClient(IHttpClientFactory httpClientFactory, SettingsService settings, ILogger<Go2RtcClient> logger)
    {
        _httpClientFactory = httpClientFactory;
        _settings = settings;
        _logger = logger;
    }

    public async Task<Go2RtcStatus> GetStatusAsync(CancellationToken cancellationToken = default)
    {
        var baseUrl = await _settings.GetGo2RtcBaseUrlAsync(cancellationToken);
        try
        {
            using var client = CreateClient();
            using var response = await client.GetAsync($"{baseUrl}/api", cancellationToken);
            if (!response.IsSuccessStatusCode)
            {
                return new Go2RtcStatus(false, baseUrl, $"HTTP {(int)response.StatusCode}");
            }

            var body = await response.Content.ReadAsStringAsync(cancellationToken);
            return new Go2RtcStatus(true, baseUrl, "Online", body);
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or UriFormatException)
        {
            _logger.LogDebug(ex, "go2rtc is offline at {BaseUrl}", baseUrl);
            return new Go2RtcStatus(false, baseUrl, "Offline");
        }
    }

    public async Task<IReadOnlyCollection<string>> ListStreamsAsync(CancellationToken cancellationToken = default)
    {
        var baseUrl = await _settings.GetGo2RtcBaseUrlAsync(cancellationToken);
        using var client = CreateClient();
        using var response = await client.GetAsync($"{baseUrl}/api/streams", cancellationToken);
        response.EnsureSuccessStatusCode();
        await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken);
        using var document = await JsonDocument.ParseAsync(stream, cancellationToken: cancellationToken);
        return document.RootElement.EnumerateObject().Select(p => p.Name).ToArray();
    }

    public async Task UpsertStreamAsync(string name, string source, CancellationToken cancellationToken = default)
    {
        var baseUrl = await _settings.GetGo2RtcBaseUrlAsync(cancellationToken);
        using var client = CreateClient();
        var url = $"{baseUrl}/api/streams?name={Uri.EscapeDataString(name)}&src={Uri.EscapeDataString(source)}";
        using var request = new HttpRequestMessage(HttpMethod.Put, url);
        using var response = await client.SendAsync(request, cancellationToken);
        if (!response.IsSuccessStatusCode)
        {
            var body = await response.Content.ReadAsStringAsync(cancellationToken);
            throw new InvalidOperationException($"go2rtc rejected stream '{name}': {(int)response.StatusCode} {RtspUrlMasker.MaskAll(body)}");
        }
    }

    public async Task DeleteStreamAsync(string name, CancellationToken cancellationToken = default)
    {
        var baseUrl = await _settings.GetGo2RtcBaseUrlAsync(cancellationToken);
        using var client = CreateClient();
        var url = $"{baseUrl}/api/streams?src={Uri.EscapeDataString(name)}";
        using var response = await client.DeleteAsync(url, cancellationToken);
        if (!response.IsSuccessStatusCode && response.StatusCode != System.Net.HttpStatusCode.NotFound)
        {
            _logger.LogWarning("Failed to delete go2rtc stream {Name}: {Status}", name, (int)response.StatusCode);
        }
    }

    public async Task<byte[]?> GetJpegAsync(string streamName, CancellationToken cancellationToken = default)
    {
        var baseUrl = await _settings.GetGo2RtcBaseUrlAsync(cancellationToken);
        try
        {
            using var client = CreateClient();
            using var response = await client.GetAsync($"{baseUrl}/api/frame.jpeg?src={Uri.EscapeDataString(streamName)}", cancellationToken);
            if (!response.IsSuccessStatusCode)
            {
                return null;
            }

            return await response.Content.ReadAsByteArrayAsync(cancellationToken);
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
        {
            _logger.LogDebug(ex, "Unable to fetch JPEG for stream {Stream}", streamName);
            return null;
        }
    }

    public async Task<HttpResponseMessage> GetStreamResponseAsync(string relativePath, CancellationToken cancellationToken = default)
    {
        var baseUrl = await _settings.GetGo2RtcBaseUrlAsync(cancellationToken);
        var client = CreateClient(Timeout.InfiniteTimeSpan);
        var request = new HttpRequestMessage(HttpMethod.Get, $"{baseUrl}{relativePath}");
        request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("*/*"));
        return await client.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, cancellationToken);
    }

    public async Task<Uri> GetWebSocketUriAsync(string streamName, CancellationToken cancellationToken = default)
    {
        var baseUrl = await _settings.GetGo2RtcBaseUrlAsync(cancellationToken);
        var builder = new UriBuilder(baseUrl)
        {
            Scheme = baseUrl.StartsWith("https", StringComparison.OrdinalIgnoreCase) ? "wss" : "ws",
            Path = "/api/ws",
            Query = $"src={Uri.EscapeDataString(streamName)}"
        };
        return builder.Uri;
    }

    private HttpClient CreateClient(TimeSpan? timeout = null)
    {
        var client = _httpClientFactory.CreateClient("go2rtc");
        client.Timeout = timeout ?? TimeSpan.FromSeconds(5);
        return client;
    }
}

public record Go2RtcStatus(bool Online, string BaseUrl, string Message, string? Raw = null);
