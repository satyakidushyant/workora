using Workora.Application.Common.Interfaces;
using Workora.Application.Features.TextMessages.Common;
using Workora.Shared.Constants.Logging;

namespace Workora.API.Services;

/// <summary>Sends queued text messages every few seconds (Sms:SendIntervalSeconds); off with Sms:Outbox:Enabled=false (FR-37.2).</summary>
public sealed class SmsOutboxHostedService : BackgroundService
{
    private static readonly TimeSpan StartDelay = TimeSpan.FromSeconds(10);

    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<SmsOutboxHostedService> _logger;
    private readonly bool _enabled;
    private readonly TimeSpan _interval;

    public SmsOutboxHostedService(IServiceScopeFactory scopeFactory, ILogger<SmsOutboxHostedService> logger, IConfiguration configuration)
    {
        _scopeFactory = scopeFactory;
        _logger = logger;
        _enabled = configuration.GetValue("Sms:Outbox:Enabled", true);
        _interval = TimeSpan.FromSeconds(Math.Max(1, configuration.GetValue("Sms:SendIntervalSeconds", 30)));
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (!_enabled) return;

        try
        {
            await Task.Delay(StartDelay, stoppingToken);
        }
        catch (OperationCanceledException)
        {
            return;
        }

        using var timer = new PeriodicTimer(_interval);
        do
        {
            try
            {
                using var scope = _scopeFactory.CreateScope();
                scope.ServiceProvider.GetRequiredService<ITenantContextSetter>().SetSystem();
                await scope.ServiceProvider.GetRequiredService<ISmsDispatcher>().SendDueAsync(stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                return;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, SmsLogMessages.RunFailed);
            }
        }
        while (await timer.WaitForNextTickAsync(stoppingToken).ConfigureAwait(false));
    }
}
