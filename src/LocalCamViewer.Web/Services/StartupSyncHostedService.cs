namespace LocalCamViewer.Web.Services;

public class StartupSyncHostedService : IHostedService
{
    private readonly IServiceProvider _services;
    private readonly ILogger<StartupSyncHostedService> _logger;

    public StartupSyncHostedService(IServiceProvider services, ILogger<StartupSyncHostedService> logger)
    {
        _services = services;
        _logger = logger;
    }

    public async Task StartAsync(CancellationToken cancellationToken)
    {
        try
        {
            using var scope = _services.CreateScope();
            var sync = scope.ServiceProvider.GetRequiredService<Go2RtcSyncService>();
            var result = await sync.SyncAsync(cancellationToken);
            _logger.LogInformation("Startup go2rtc sync: {Message}", result.Message);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Startup go2rtc sync skipped.");
        }
    }

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;
}
