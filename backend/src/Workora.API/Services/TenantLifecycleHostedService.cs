using Workora.Application.Common.Interfaces;
using Workora.Shared.Constants.Logging;

namespace Workora.API.Services;

/// <summary>
/// Runs <see cref="ITenantLifecycleRunner"/> shortly after start-up and then every hour.
/// </summary>
public sealed class TenantLifecycleHostedService : BackgroundService
{
    private static readonly TimeSpan Interval = TimeSpan.FromHours(1);
    private static readonly TimeSpan StartDelay = TimeSpan.FromMinutes(1);

    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<TenantLifecycleHostedService> _logger;

    /// <summary>
    /// Initializes a new instance of the <see cref="TenantLifecycleHostedService"/> class.
    /// </summary>
    public TenantLifecycleHostedService(IServiceScopeFactory scopeFactory, ILogger<TenantLifecycleHostedService> logger)
    {
        _scopeFactory = scopeFactory;
        _logger = logger;
    }

    /// <inheritdoc />
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        try
        {
            await Task.Delay(StartDelay, stoppingToken);
        }
        catch (OperationCanceledException)
        {
            return;
        }

        using var timer = new PeriodicTimer(Interval);
        do
        {
            try
            {
                using var scope = _scopeFactory.CreateScope();
                var runner = scope.ServiceProvider.GetRequiredService<ITenantLifecycleRunner>();
                await runner.RunAsync(DateOnly.FromDateTime(DateTime.UtcNow), stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                return;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, TenancyLogMessages.TenantLifecycleRunFailed);
            }
        }
        while (await timer.WaitForNextTickAsync(stoppingToken).ConfigureAwait(false));
    }
}
