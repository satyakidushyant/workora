using Microsoft.EntityFrameworkCore;
using Workora.Application.Common.Interfaces;
using Workora.Application.Features.SuperAdmin.DTOs;
using Workora.Domain.Enums;

namespace Workora.Persistence.Services;

/// <summary>
/// EF implementation of <see cref="IPlatformMetricsReader"/>: grouped reads across every organization, with the
/// tenant filters switched off, so the dashboard costs a fixed number of queries however many organizations there are.
/// </summary>
public sealed class PlatformMetricsReader : IPlatformMetricsReader
{
    private readonly AppDbContext _db;

    /// <summary>
    /// Initializes a new instance of the <see cref="PlatformMetricsReader"/> class.
    /// </summary>
    public PlatformMetricsReader(AppDbContext db)
    {
        _db = db;
    }

    /// <inheritdoc />
    public async Task<PlatformMetricsData> ReadAsync(DateTimeOffset failedSince, CancellationToken cancellationToken = default)
    {
        var tenants = await _db.Tenants.AsNoTracking()
            .Select(t => new PlatformTenantRow(t.Id, t.Status))
            .ToListAsync(cancellationToken);

        var subscriptions = await _db.TenantSubscriptions.IgnoreQueryFilters().AsNoTracking()
            .Where(s => s.IsCurrent)
            .Select(s => new PlatformSubscriptionRow(s.TenantId, s.Status, s.PlanId, s.Plan.Name, s.Plan.Price, s.Plan.BillingCycle, s.SeatLimit))
            .ToListAsync(cancellationToken);

        var planModules = (await _db.SubscriptionPlans.AsNoTracking()
                .Select(p => new { p.Id, Codes = p.Modules.Select(m => m.ModuleCode).ToList() })
                .ToListAsync(cancellationToken))
            .ToDictionary(p => p.Id, p => (IReadOnlyList<string>)p.Codes);

        var overrides = await _db.TenantModuleOverrides.IgnoreQueryFilters().AsNoTracking()
            .Select(o => new PlatformOverrideRow(o.TenantId, o.ModuleCode, o.IsEnabled))
            .ToListAsync(cancellationToken);

        var seats = await _db.Employees.IgnoreQueryFilters().AsNoTracking()
            .Where(e => !e.IsDeleted && PlanLimitService.SeatStatuses.Contains(e.EmploymentStatus))
            .GroupBy(e => e.TenantId)
            .Select(g => new { g.Key, Count = g.Count() })
            .ToDictionaryAsync(g => g.Key, g => g.Count, cancellationToken);

        var organizationUsers = await _db.Users.IgnoreQueryFilters().AsNoTracking()
            .CountAsync(u => u.TenantId != null && u.IsActive && !u.IsDeleted, cancellationToken);
        var platformStaff = await _db.Users.IgnoreQueryFilters().AsNoTracking()
            .CountAsync(u => u.TenantId == null && u.IsActive && !u.IsDeleted, cancellationToken);
        var activePlans = await _db.SubscriptionPlans.CountAsync(p => p.IsActive, cancellationToken);

        var emails = _db.OutboundEmails.IgnoreQueryFilters().AsNoTracking();
        var sms = _db.OutboundSms.IgnoreQueryFilters().AsNoTracking();
        var outbox = new PlatformOutboxCounts(
            await emails.CountAsync(e => e.Status == EmailStatus.Pending, cancellationToken),
            await emails.CountAsync(e => e.Status == EmailStatus.Failed && e.QueuedAt >= failedSince, cancellationToken),
            await sms.CountAsync(s => s.Status == SmsStatus.Pending, cancellationToken),
            await sms.CountAsync(s => s.Status == SmsStatus.Failed && s.QueuedAt >= failedSince, cancellationToken),
            await emails.Where(e => e.Status == EmailStatus.Pending).MinAsync(e => (DateTimeOffset?)e.QueuedAt, cancellationToken));

        return new PlatformMetricsData(tenants, subscriptions, planModules, overrides, seats, organizationUsers, platformStaff, activePlans, outbox);
    }
}
