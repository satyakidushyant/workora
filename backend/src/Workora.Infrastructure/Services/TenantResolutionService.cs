using Workora.Application.Common.Interfaces;

namespace Workora.Infrastructure.Services;

/// <summary>
/// Legacy adapter kept so existing list/dashboard handlers keep their signature while tenancy moves to
/// <see cref="ITenantContext"/> and EF Core query filters. It no longer looks anything up: the tenant and
/// active company come from the JWT claims resolved by the tenant middleware.
/// Remove once handlers read <see cref="ITenantContext"/> directly (MultiTenancy_Architecture.md §16, P2 follow-up).
/// </summary>
public class TenantResolutionService : ITenantResolutionService
{
    private readonly ITenantContext _tenantContext;

    /// <summary>
    /// Initializes a new instance of the <see cref="TenantResolutionService"/> class.
    /// </summary>
    public TenantResolutionService(ITenantContext tenantContext)
    {
        _tenantContext = tenantContext;
    }

    /// <inheritdoc />
    public Task<int?> GetCurrentCompanyIdAsync(int? requestedCompanyId = null, CancellationToken ct = default)
    {
        // Platform scope (SuperAdmin outside support mode): may look at any company, or all of them.
        if (_tenantContext.BypassTenantFilter)
        {
            return Task.FromResult(requestedCompanyId);
        }

        // No tenant at all: return an id that matches nothing so queries come back empty.
        if (!_tenantContext.HasTenant)
        {
            return Task.FromResult<int?>(-1);
        }

        // Tenant user or support mode: a requested company is honoured only if it is one of the allowed companies.
        if (requestedCompanyId.HasValue && _tenantContext.AllowedCompanyIds.Contains(requestedCompanyId.Value))
        {
            return Task.FromResult(requestedCompanyId);
        }

        // No active company (e.g. support mode without X-Company-Id): use the tenant's first company.
        var fallback = _tenantContext.AllowedCompanyIds.Count > 0 ? _tenantContext.AllowedCompanyIds.Min() : -1;
        return Task.FromResult<int?>(_tenantContext.CompanyId ?? fallback);
    }
}
