namespace LocalCamViewer.Web.Services;

public class MediaLibraryService
{
    private readonly SettingsService _settings;

    public MediaLibraryService(SettingsService settings)
    {
        _settings = settings;
    }

    public async Task<IReadOnlyList<MediaItem>> ListAsync(CancellationToken cancellationToken = default)
    {
        var snapshots = await ListDirectoryAsync(await _settings.SnapshotsDirectoryAsync(cancellationToken), "snapshot", cancellationToken);
        var clips = await ListDirectoryAsync(await _settings.ClipsDirectoryAsync(cancellationToken), "clip", cancellationToken);
        return snapshots.Concat(clips).OrderByDescending(i => i.CreatedAt).ToList();
    }

    public async Task<MediaItem?> FindAsync(string kind, string fileName, CancellationToken cancellationToken = default)
    {
        if (!IsSafeFileName(fileName))
        {
            return null;
        }

        var directory = kind == "clip"
            ? await _settings.ClipsDirectoryAsync(cancellationToken)
            : await _settings.SnapshotsDirectoryAsync(cancellationToken);
        var path = Path.Combine(directory, fileName);
        if (!File.Exists(path))
        {
            return null;
        }

        var info = new FileInfo(path);
        return new MediaItem(kind, fileName, path, info.Length, info.LastWriteTimeUtc);
    }

    public async Task<bool> DeleteAsync(string kind, string fileName, CancellationToken cancellationToken = default)
    {
        var item = await FindAsync(kind, fileName, cancellationToken);
        if (item is null)
        {
            return false;
        }

        File.Delete(item.FullPath);
        return true;
    }

    public static bool IsSafeFileName(string fileName) =>
        !string.IsNullOrWhiteSpace(fileName) &&
        fileName.IndexOfAny(Path.GetInvalidFileNameChars()) < 0 &&
        !fileName.Contains("..", StringComparison.Ordinal) &&
        Path.GetFileName(fileName) == fileName;

    private static Task<List<MediaItem>> ListDirectoryAsync(string directory, string kind, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (!Directory.Exists(directory))
        {
            return Task.FromResult(new List<MediaItem>());
        }

        var items = Directory.GetFiles(directory)
            .Select(path => new FileInfo(path))
            .Select(info => new MediaItem(kind, info.Name, info.FullName, info.Length, info.LastWriteTimeUtc))
            .ToList();
        return Task.FromResult(items);
    }
}

public record MediaItem(string Kind, string FileName, string FullPath, long SizeBytes, DateTime CreatedAt);
