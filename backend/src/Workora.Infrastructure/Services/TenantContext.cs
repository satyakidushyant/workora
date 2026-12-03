using Workora.Application.Common.Interfaces;
using Workora.Domain.Enums;

namespace Workora.Infrastructure.Services;

/// <summary>
/// Scoped holder of the current tenant scope. Registered once and exposed as both
/// <see cref="ITenantContext"/> (read) and <see cref="ITenantContextSetter"/> (write).
/// Defaults to an empty, non-bypassing scope so that anything unresolved fails closed.
/// </summary>
public sealed class TenantContext : ITenantContext, ITenantContextSetter
{
    private static readonly IReadOnlyCollection<int> NoCompanies = Array.Empty<int>();

    /// <inheritdoc />
    public int? TenantId { get; private set; }

    /// <inheritdoc />
    public Guid? TenantUuid { get; private set; }

    /// <inheritdoc />
    public TenantStatus? TenantStatus { get; private set; }

    /// <inheritdoc />
    public int? CompanyId { get; private set; }

    /// <inheritdoc />
    public Guid? CompanyUuid { get; private set; }

    /// <inheritdoc />
    public IReadOnlyCollection<int> AllowedCompanyIds { get; private set; } = NoCompanies;

    /// <inheritdoc />
    public bool IsPlatformUser { get; private set; }

    /// <inheritdoc />
    public bool IsSupportMode { get; private set; }

    /// <inheritdoc />
    public bool IsSupportWriteAllowed { get; private set; }

    /// <inheritdoc />
    public bool IsSystem { get; private set; }

    /// <inheritdoc />
    public bool BypassTenantFilter => IsSystem || (IsPlatformUser && !IsSupportMode);

    /// <inheritdoc />
    public bool HasTenant => TenantId.HasValue;

    /// <inheritdoc />
    public bool CanViewSensitiveData => !IsSupportMode || IsSupportSensitiveAllowed;

    private bool IsSupportSensitiveAllowed { get; set; }

    /// <inheritdoc />
    public void SetTenant(TenantContextSnapshot snapshot)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        TenantId = snapshot.TenantId;
        TenantUuid = snapshot.TenantUuid;
        TenantStatus = snapshot.TenantStatus;
        CompanyId = snapshot.CompanyId;
        CompanyUuid = snapshot.CompanyUuid;
        AllowedCompanyIds = snapshot.AllowedCompanyIds.ToArray();
        IsPlatformUser = snapshot.IsPlatformUser;
        IsSupportMode = snapshot.IsSupportMode;
        IsSupportWriteAllowed = snapshot.IsSupportWriteAllowed;
        IsSupportSensitiveAllowed = snapshot.IsSupportSensitiveAllowed;
        IsSystem = false;
    }

    /// <inheritdoc />
    public void AddAllowedCompany(int companyId)
    {
        if (TenantId.HasValue && companyId > 0 && !AllowedCompanyIds.Contains(companyId))
        {
            AllowedCompanyIds = AllowedCompanyIds.Append(companyId).ToArray();
        }
    }

    /// <inheritdoc />
    public void SetPlatform()
    {
        Reset();
        IsPlatformUser = true;
    }

    /// <inheritdoc />
    public void SetSystem()
    {
        Reset();
        IsSystem = true;
    }

    private void Reset()
    {
        IsSupportSensitiveAllowed = false;
        TenantId = null;
        TenantUuid = null;
        TenantStatus = null;
        CompanyId = null;
        CompanyUuid = null;
        AllowedCompanyIds = NoCompanies;
        IsPlatformUser = false;
        IsSupportMode = false;
        IsSupportWriteAllowed = false;
        IsSystem = false;
    }
}
