using Workora.Application.Common.Interfaces;
using Workora.Domain.Entities;
using Workora.Domain.Interfaces;

namespace Workora.Application.Common.Security;

/// <summary>
/// Finds the employee record of the signed-in user.
/// </summary>
public static class CurrentEmployee
{
    /// <summary>
    /// Returns the caller's employee record (with department, designation and branch), or null when the user has none.
    /// </summary>
    public static async Task<Employee?> GetAsync(
        ICurrentUserService currentUser,
        IUserRepository users,
        IEmployeeRepository employees,
        CancellationToken cancellationToken)
    {
        if (currentUser.UserId == null)
        {
            return null;
        }

        var user = await users.GetByUuidAsync(currentUser.UserId.Value, cancellationToken);
        return user == null ? null : await employees.GetByUserIdAsync(user.Id, cancellationToken);
    }
}
