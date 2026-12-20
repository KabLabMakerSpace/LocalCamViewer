using System.Text.RegularExpressions;

namespace LocalCamViewer.Core;

public static partial class RtspUrlMasker
{
    public static string Mask(string? url)
    {
        if (string.IsNullOrWhiteSpace(url))
        {
            return string.Empty;
        }

        return MaskCore(url);
    }

    public static string MaskAll(string? text)
    {
        if (string.IsNullOrEmpty(text))
        {
            return string.Empty;
        }

        return UrlRegex().Replace(text, match => MaskCore(match.Value));
    }

    public static bool ContainsCredentials(string? url)
    {
        if (string.IsNullOrWhiteSpace(url))
        {
            return false;
        }

        return !string.Equals(url, MaskCore(url), StringComparison.Ordinal);
    }

    private static string MaskCore(string url)
    {
        var scheme = url.IndexOf("://", StringComparison.Ordinal);
        if (scheme < 0)
        {
            return url;
        }

        var start = scheme + 3;
        var slash = url.IndexOf('/', start);
        var authorityEnd = slash < 0 ? url.Length : slash;
        var at = url.LastIndexOf('@', authorityEnd - 1, authorityEnd - start);
        if (at < start)
        {
            return url;
        }

        var colon = url.IndexOf(':', start);
        if (colon < 0 || colon > at)
        {
            return url;
        }

        return string.Concat(url.AsSpan(0, colon + 1), "****", url.AsSpan(at));
    }

    [GeneratedRegex(@"[a-zA-Z][a-zA-Z0-9+.-]*://[^\s]+", RegexOptions.CultureInvariant)]
    private static partial Regex UrlRegex();
}
