using Workora.Application.Common.Exceptions;
using Workora.Application.Common.Interfaces;
using Workora.Domain.Entities;
using Workora.Domain.Interfaces;
using Workora.Shared.Constants.Authorization;
using Workora.Shared.Constants.Errors;
using Workora.Shared.Constants.Messages;

namespace Workora.Application.Common.Tenancy;

/// <summary>
/// Role rules for a multi-tenant platform (MultiTenancy_Architecture.md §6.2):
/// <list type="bullet">
/// <item>Shared system roles and other tenants' roles cannot be changed from a tenant scope.</item>
/// <item>Platform permissions (<c>superadmin.*</c>, <c>platform.*</c>) can only belong to platform roles.</item>
/// <item>Platform roles can only be given to platform users, and tenant roles only to users of that tenant.</item>
/// </list>
/// </summary>
public sealed class RoleGuard : IRoleGuard
{
    private readonly ITenantContext _tenantContext;
    private readonly IPermissionRepository _permissionRepository;

    /// <summary>
    /// Initializes a new instance of the <see cref="RoleGuard"/> class.
    /// </summary>
    public RoleGuard(ITenantContext tenantContext, IPermissionRepository permissionRepository)
    {
        _tenantContext = tenantContext;
        _permissionRepository = permissionRepository;
    }

    /// <summary>Returns true for permission codes that only platform roles may hold.</summary>
    public static bool IsPlatformPermission(string code) =>
        code.StartsWith(PermissionPrefixes.SuperAdmin, StringComparison.OrdinalIgnoreCase) ||
        code.StartsWith(PermissionPrefixes.Platform, StringComparison.OrdinalIgnoreCase);

    /// <summary>
    /// Throws when the caller may not change <paramref name="role"/>: a tenant scope may only change its own custom roles.
    /// </summary>
    public void EnsureEditable(Role role)
    {
        if (_tenantContext.HasTenant && role.TenantId != _tenantContext.TenantId)
        {
            throw new TenantAccessException(403, TenancyErrorCodes.RoleNotEditable,
                string.Format(TenancyMessages.IsSystemRoleAndCannotBeFormat, role.Name));
        }
    }

    /// <summary>
    /// Throws when <paramref name="permissionIds"/> contains a platform permission and the role is not a platform role.
    /// </summary>
    public async Task EnsureAssignableAsync(bool isPlatformRole, IEnumerable<int> permissionIds, CancellationToken cancellationToken)
    {
        if (isPlatformRole)
        {
            return;
        }

        var ids = permissionIds.Distinct().ToList();
        if (ids.Count == 0)
        {
            return;
        }

        var permissions = await _permissionRepository.GetByIdsAsync(ids, cancellationToken);
        var platform = permissions.Where(p => IsPlatformPermission(p.Code)).Select(p => p.Code).ToList();
        if (platform.Count > 0)
        {
            throw new TenantAccessException(403, TenancyErrorCodes.PermissionNotAssignable,
                string.Format(TenancyMessages.PlatformPermissionsCannotBeGrantedToFormat, string.Join(", ", platform)));
        }
    }

    /// <summary>
    /// Throws when a role cannot be given to <paramref name="user"/>.
    /// </summary>
    public static void EnsureAssignableTo(User user, IEnumerable<Role> roles)
    {
        foreach (var role in roles)
        {
            var allowed = user.TenantId is null
                ? role.IsPlatformRole || role.TenantId is null
                : !role.IsPlatformRole && (role.TenantId is null || role.TenantId == user.TenantId);

            if (!allowed)
            {
                throw new TenantAccessException(403, TenancyErrorCodes.RoleNotAssignable,
                    string.Format(TenancyMessages.RoleCannotBeGivenToThisFormat, role.Name));
            }
        }
    }
}
