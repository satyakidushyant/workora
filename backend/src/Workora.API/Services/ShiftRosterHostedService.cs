using Workora.Application.Common.Interfaces;
using Workora.Application.Features.Shifts.Common;
using Workora.Shared.Constants.Logging;

namespace Workora.API.Services;

/// <summary>
/// Keeps every running roster written out <c>RosterLimits.FillAheadDays</c> ahead (<see cref="IRosterFiller.ExtendDueAsync"/>), shortly
/// after start-up and then once a day. Each tenant is processed in its own scope with only that tenant in context.
/// </summary>
public sealed class ShiftRosterHostedService : BackgroundService
{
    private static readonly TimeSpan Interval = TimeSpan.FromHours(24);
    private static readonly TimeSpan StartDelay = TimeSpan.FromMinutes(5);

    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<ShiftRosterHostedService> _logger;

    /// <summary>
    /// Initializes a new instance of the <see cref="ShiftRosterHostedService"/> class.
    /// </summary>
    public ShiftRosterHostedService(IServiceScopeFactory scopeFactory, ILogger<ShiftRosterHostedService> logger)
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
                await RunOnceAsync(stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                return;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, ShiftRosterLogMessages.FillRunFailed);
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
                var filler = services.GetRequiredService<IRosterFiller>();
                var extended = await filler.ExtendDueAsync(cancellationToken);
                if (extended > 0)
                {
                    _logger.LogInformation(ShiftRosterLogMessages.FillTenantDone, filler.Today(), tenantId, extended);
                }
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                _logger.LogError(ex, ShiftRosterLogMessages.FillTenantFailed, tenantId);
            }
        }
    }
}
