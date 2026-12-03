namespace Workora.Application.Common.Interfaces;

/// <summary>
/// The data that decides which companies a user may work in.
/// </summary>
/// <param name="UserId">The user's internal id.</param>
/// <param name="TenantId">The user's tenant, or null for platform users.</param>
/// <param name="EmployeeCompanyId">The company of the user's employee record, if any.</param>
/// <param name="Grants">The user's company access rows.</param>
/// <param name="SecurityVersion">The user's security version (claim <c>sv</c>).</param>
/// <param name="IsActive">Whether the user account is active.</param>
public sealed record UserAccessInfo(
    int UserId,
    int? TenantId,
    int? EmployeeCompanyId,
    IReadOnlyList<CompanyGrant> Grants,
    int SecurityVersion = 1,
    bool IsActive = true);
