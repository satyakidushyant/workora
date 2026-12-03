using Workora.Domain.Enums;

namespace Workora.Application.Common.Interfaces;

/// <summary>
/// Values used to populate a tenant scope.
/// </summary>
public sealed record TenantContextSnapshot(
    int TenantId,
    Guid TenantUuid,
    TenantStatus TenantStatus,
    int? CompanyId,
    Guid? CompanyUuid,
    IReadOnlyCollection<int> AllowedCompanyIds,
    bool IsPlatformUser = false,
    bool IsSupportMode = false,
    bool IsSupportWriteAllowed = false,
    bool IsSupportSensitiveAllowed = false);
