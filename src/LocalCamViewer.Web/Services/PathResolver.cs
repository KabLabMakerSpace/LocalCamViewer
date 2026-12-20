using LocalCamViewer.Web.Options;
using Microsoft.Extensions.Options;

namespace LocalCamViewer.Web.Services;

public class PathResolver
{
    private readonly IHostEnvironment _environment;
    private readonly LocalCamOptions _options;

    public PathResolver(IHostEnvironment environment, IOptions<LocalCamOptions> options)
    {
        _environment = environment;
        _options = options.Value;
    }

    public string ContentRoot => _environment.ContentRootPath;

    public string Resolve(string path) =>
        Path.IsPathRooted(path) ? path : Path.GetFullPath(Path.Combine(_environment.ContentRootPath, path));

    public string DatabasePath => Resolve(_options.DatabasePath);

    public string DefaultMediaRoot => Resolve(_options.MediaRoot);

    public string Go2RtcYamlPath => Path.Combine(Path.GetDirectoryName(DatabasePath)!, "go2rtc.yaml");
}
