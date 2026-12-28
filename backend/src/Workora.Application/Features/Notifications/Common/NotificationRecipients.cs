namespace Workora.Application.Features.Notifications.Common;

/// <summary>
/// Who a notification goes to: the sign-ins of some employees, the users holding a permission in a company, or both.
/// The person acting is never notified of their own action.
/// </summary>
public sealed record NotificationRecipients(IReadOnlyCollection<int> EmployeeIds, string? Permission = null, int? CompanyId = null,
    bool PreferEmployees = false, bool IncludeActor = false, int? RoleId = null, string? FallbackPermission = null)
{
    /// <summary>The users who hold the role and whose roles grant <paramref name="permission"/> in the company.</summary>
    public static NotificationRecipients RoleHolders(int roleId, string permission, int companyId) =>
        new(Array.Empty<int>(), permission, companyId, RoleId: roleId);

    /// <summary>The sign-ins of these employees.</summary>
    public static NotificationRecipients Employees(params int[] employeeIds) => new(employeeIds);

    /// <summary>The users whose roles grant <paramref name="permission"/> in the company, and these employees as well.</summary>
    public static NotificationRecipients PermissionHolders(string permission, int companyId, params int[] alsoEmployeeIds) =>
        new(alsoEmployeeIds, permission, companyId);

    /// <summary>
    /// Whoever should act on a request: the employee's manager when the manager holds <paramref name="permission"/>,
    /// otherwise every user in the company who holds <paramref name="fallbackPermission"/> (or, without one, <paramref name="permission"/>).
    /// </summary>
    public static NotificationRecipients Approvers(string permission, int companyId, int? managerEmployeeId,
        string? fallbackPermission = null) =>
        new(managerEmployeeId.HasValue ? new[] { managerEmployeeId.Value } : Array.Empty<int>(), permission, companyId, PreferEmployees: true,
            FallbackPermission: fallbackPermission);
}
