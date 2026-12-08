using Workora.Application.Common.Interfaces;
using Workora.Application.Features.Emails.Common;
using Workora.Shared.Constants.Logging;

namespace Workora.API.Services;

/// <summary>
/// Sends the email outbox every <c>Email:SendIntervalSeconds</c> (30 by default) in system scope, trying failed emails again later and
/// deleting old ones (FR-37.2). <c>Email:Outbox:Enabled</c> false turns it off, for example on all but one instance.
/// </summary>
public sealed class EmailOutboxHostedService : BackgroundService
{
    private static readonly TimeSpan StartDelay = TimeSpan.FromSeconds(10);

    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<EmailOutboxHostedService> _logger;
    private readonly bool _enabled;
    private readonly TimeSpan _interval;

    /// <summary>Initializes a new instance.</summary>
    public EmailOutboxHostedService(IServiceScopeFactory scopeFactory, ILogger<EmailOutboxHostedService> logger, IConfiguration configuration)
    {
        _scopeFactory = scopeFactory;
        _logger = logger;
        _enabled = configuration.GetValue("Email:Outbox:Enabled", true);
        _interval = TimeSpan.FromSeconds(Math.Max(1, configuration.GetValue("Email:SendIntervalSeconds", 30)));
    }

    /// <inheritdoc />
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (!_enabled)
        {
            return;
        }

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
                await scope.ServiceProvider.GetRequiredService<IEmailDispatcher>().SendDueAsync(stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                return;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, EmailLogMessages.RunFailed);
            }
        }
        while (await timer.WaitForNextTickAsync(stoppingToken).ConfigureAwait(false));
    }
}
