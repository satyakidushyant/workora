using Microsoft.EntityFrameworkCore;
using Workora.Application.Common.Exceptions;
using Workora.Application.Common.Interfaces;
using Workora.Application.Common.Tenancy;
using Workora.Domain.Enums;

namespace Workora.Persistence.Services;

/// <summary>
/// Seat and company cap checks on the request's <see cref="AppDbContext"/>, inside the command transaction.
/// </summary>
public sealed class PlanLimitService : IPlanLimitService
{
    private static readonly EmploymentStatus[] SeatStatuses =
    {
        EmploymentStatus.Active,
        EmploymentStatus.Probation,
        EmploymentStatus.OnLeave
    };

    private readonly AppDbContext _db;
    private readonly ITenantContext _tenant;

    /// <summary>
    /// Initializes a new instance of the <see cref="PlanLimitService"/> class.
    /// </summary>
    public PlanLimitService(AppDbContext db, ITenantContext tenant)
    {
        _db = db;
        _tenant = tenant;
    }

    /// <inheritdoc />
    public async Task EnsureSeatsAvailableAsync(int requested, CancellationToken ct = default)
    {
        if (requested <= 0 || _tenant.TenantId is not { } tenantId)
        {
            return;
        }

        var limits = await LockCurrentSubscriptionAsync(tenantId, ct);
        if (limits == null)
        {
            return;
        }

        var active = await CountActiveSeatsAsync(tenantId, ct);
        if (active + requested > limits.Value.SeatLimit)
        {
            throw new TenantAccessException(422, TenancyErrorCodes.PlanSeatCapExceeded,
                $"Your plan allows {limits.Value.SeatLimit} active employees. You have {active}, so {requested} more cannot be added.",
                new { seatLimit = limits.Value.SeatLimit, activeSeats = active, requested });
        }
    }

    /// <inheritdoc />
    public async Task EnsureCompanySlotAvailableAsync(int tenantId, CancellationToken ct = default)
    {
        var limits = await LockCurrentSubscriptionAsync(tenantId, ct);
        if (limits == null)
        {
            return;
        }

        var companies = await _db.Companies
            .IgnoreQueryFilters([QueryFilters.Tenant, QueryFilters.Company])
            .CountAsync(c => c.TenantId == tenantId && !c.IsDeleted, ct);

        if (companies + 1 > limits.Value.CompanyLimit)
        {
            throw new TenantAccessException(422, TenancyErrorCodes.PlanCompanyCapExceeded,
                $"Your plan allows {limits.Value.CompanyLimit} companies and you already have {companies}.",
                new { companyLimit = limits.Value.CompanyLimit, companies });
        }
    }

    /// <inheritdoc />
    public Task<int> CountActiveSeatsAsync(int tenantId, CancellationToken ct = default) =>
        _db.Employees
            .IgnoreQueryFilters([QueryFilters.Tenant, QueryFilters.Company])
            .CountAsync(e => e.TenantId == tenantId && !e.IsDeleted && SeatStatuses.Contains(e.EmploymentStatus), ct);

    private async Task<(int SeatLimit, int CompanyLimit)?> LockCurrentSubscriptionAsync(int tenantId, CancellationToken ct)
    {
        await _db.EnsureTransactionAsync(ct);

        var rows = await _db.Database
            .SqlQuery<SubscriptionLimits>($"""
                SELECT seat_limit, company_limit
                FROM tenant_subscriptions
                WHERE tenant_id = {tenantId} AND is_current
                FOR UPDATE
                """)
            .ToListAsync(ct);

        return rows.Count == 0 ? null : (rows[0].SeatLimit, rows[0].CompanyLimit);
    }

    /// <summary>Row shape of the locked subscription query.</summary>
    public sealed class SubscriptionLimits
    {
        /// <summary>Gets or sets the seat limit.</summary>
        public int SeatLimit { get; set; }

        /// <summary>Gets or sets the company limit.</summary>
        public int CompanyLimit { get; set; }
    }
}
