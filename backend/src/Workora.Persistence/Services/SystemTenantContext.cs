using Workora.Application.Common.Interfaces;
using Workora.Domain.Enums;

namespace Workora.Persistence.Services;

/// <summary>
/// A fixed system scope for infrastructure services that open their own <see cref="AppDbContext"/>:
/// every tenant filter is bypassed and nothing is stamped. Never use it for request handling.
/// </summary>
internal sealed class SystemTenantContext : ITenantContext
{
    /// <summary>The shared instance.</summary>
    public static readonly SystemTenantContext Instance = new();

    public int? TenantId => null;
    public Guid? TenantUuid => null;
    public TenantStatus? TenantStatus => null;
    public int? CompanyId => null;
    public Guid? CompanyUuid => null;
    public IReadOnlyCollection<int> AllowedCompanyIds { get; } = Array.Empty<int>();
    public bool IsPlatformUser => false;
    public bool IsSupportMode => false;
    public bool IsSupportWriteAllowed => false;
    public bool IsSystem => true;
    public bool BypassTenantFilter => true;
    public bool HasTenant => false;
    public bool CanViewSensitiveData => true;
}
