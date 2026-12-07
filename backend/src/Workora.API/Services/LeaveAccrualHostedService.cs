using Workora.Application.Common.Interfaces;
using Workora.Application.Features.Leave.Common;
using Workora.Shared.Constants.Logging;

namespace Workora.API.Services;

/// <summary>
/// Credits monthly leave and carries unused leave into the new year, shortly after start-up and then every six hours.
/// Each tenant is processed in its own scope with only that tenant in context (FR-21.2), one company at a time.
/// </summary>
public sealed class LeaveAccrualHostedService : BackgroundService
{
    private static readonly TimeSpan Interval = TimeSpan.FromHours(6);
    private static readonly TimeSpan StartDelay = TimeSpan.FromMinutes(2);

    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<LeaveAccrualHostedService> _logger;

    /// <summary>
    /// Initializes a new instance of the <see cref="LeaveAccrualHostedService"/> class.
    /// </summary>
    public LeaveAccrualHostedService(IServiceScopeFactory scopeFactory, ILogger<LeaveAccrualHostedService> logger)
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
                await RunOnceAsync(DateOnly.FromDateTime(DateTime.UtcNow), stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                return;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, LeaveLogMessages.LeaveAccrualRunFailed);
            }
        }
        while (await timer.WaitForNextTickAsync(stoppingToken).ConfigureAwait(false));
    }

    private async Task RunOnceAsync(DateOnly today, CancellationToken cancellationToken)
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
                var processor = services.GetRequiredService<ILeaveAccrualProcessor>();
                foreach (var companyId in companies)
                {
                    var result = await processor.RunAsync(companyId, today, cancellationToken);
                    if (result.BalancesCredited + result.BalancesCarried > 0)
                    {
                        _logger.LogInformation(LeaveLogMessages.LeaveAccrualCompanyDone, today, companyId,
                            result.BalancesCredited, result.DaysCredited, result.BalancesCarried, result.DaysCarried);
                    }
                }
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                _logger.LogError(ex, LeaveLogMessages.LeaveAccrualTenantFailed, tenantId);
            }
        }
    }
}
