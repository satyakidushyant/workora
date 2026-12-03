using Workora.Application.Common.Exceptions;
using Workora.Application.Common.Interfaces;
using Workora.Domain.Entities;
using Workora.Domain.Interfaces;

namespace Workora.Application.Common.Tenancy;

/// <summary>
/// Role rules for a multi-tenant platform (MultiTenancy_Architecture.md §6.2):
/// <list type="bullet">
/// <item>Shared system roles and other tenants' roles cannot be changed from a tenant scope.</item>
/// <item>Platform permissions (<c>superadmin.*</c>, <c>platform.*</c>) can only belong to platform roles.</item>
/// <item>Platform roles can only be given to platform users, and tenant roles only to users of that tenant.</item>
/// </list>
/// </summary>
public interface IRoleGuard
{
    /// <summary>
    /// Throws when the caller may not change <paramref name="role"/>: a tenant scope may only change its own custom roles.
    /// </summary>
    void EnsureEditable(Role role);

    /// <summary>
    /// Throws when <paramref name="permissionIds"/> contains a platform permission and the role is not a platform role.
    /// </summary>
    Task EnsureAssignableAsync(bool isPlatformRole, IEnumerable<int> permissionIds, CancellationToken cancellationToken);
}
