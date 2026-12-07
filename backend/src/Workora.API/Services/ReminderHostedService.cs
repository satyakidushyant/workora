using Workora.Application.Common.Interfaces;
using Workora.Application.Features.Notifications.Common;
using Workora.Shared.Constants.Logging;

namespace Workora.API.Services;

/// <summary>
/// Sends the daily reminders (missed punches and expiring documents, FR-37.1) every hour from 9:00 India time; each reminder is recorded,
/// so it goes out once however often this runs. Each tenant is processed in its own scope with only that tenant in context, one company
/// at a time. Setting <c>Reminders:Enabled</c> to false turns it off (for example on all but one instance); the run-now endpoint still works.
/// </summary>
public sealed class ReminderHostedService : BackgroundService
{
    private static readonly TimeSpan Interval = TimeSpan.FromHours(1);
    private static readonly TimeSpan StartDelay = TimeSpan.FromMinutes(3);

    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<ReminderHostedService> _logger;
    private readonly bool _enabled;

    /// <summary>Initializes a new instance of the <see cref="ReminderHostedService"/> class.</summary>
    public ReminderHostedService(IServiceScopeFactory scopeFactory, ILogger<ReminderHostedService> logger, IConfiguration configuration)
    {
        _scopeFactory = scopeFactory;
        _logger = logger;
        _enabled = configuration.GetValue("Reminders:Enabled", true);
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

        using var timer = new PeriodicTimer(Interval);
        do
        {
            try
            {
                if (ReminderRules.DueNow(DateTimeOffset.UtcNow)) await RunOnceAsync(stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                return;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, ReminderLogMessages.RunFailed);
            }
        }
        while (await timer.WaitForNextTickAsync(stoppingToken).ConfigureAwait(false));
    }

    private async Task RunOnceAsync(CancellationToken cancellationToken)
    {
        IReadOnlyList<int> tenantIds;
        using (var scope = _scopeFactory.CreateScope())
        {
            tenantIds = await scope.ServiceProvider.GetRequiredService<ITenantDirectory>().GetRunningTenantIdsAsync(cancellationToken);
        }

        foreach (var tenantId in tenantIds)
        {
            try
            {
                using var scope = _scopeFactory.CreateScope();
                var services = scope.ServiceProvider;
                var tenant = await services.GetRequiredService<ITenantSnapshotProvider>().GetByIdAsync(tenantId, cancellationToken);
                if (tenant == null)
                {
                    continue;
                }

                var companies = tenant.Companies.Where(c => c.IsActive).Select(c => c.Id).ToArray();
                services.GetRequiredService<ITenantContextSetter>()
                    .SetTenant(new TenantContextSnapshot(tenant.Id, tenant.Uuid, tenant.Status, null, null, companies));
                var sender = services.GetRequiredService<IReminderSender>();
                foreach (var companyId in companies)
                {
                    var run = await sender.SendDueAsync(companyId, DateTimeOffset.UtcNow, cancellationToken);
                    if (run.MissedPunches + run.Documents + run.Summaries > 0)
                    {
                        _logger.LogInformation(ReminderLogMessages.CompanyDone, companyId, run.MissedPunches, run.Documents, run.Summaries);
                    }
                }
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                _logger.LogError(ex, ReminderLogMessages.TenantFailed, tenantId);
            }
        }
    }
}
