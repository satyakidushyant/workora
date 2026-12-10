using Workora.Domain.Entities;
using Workora.Domain.Enums;
using Workora.Domain.Interfaces;
using Workora.Shared.Constants.Messages;

namespace Workora.Application.Features.Users.Common;

/// <summary>
/// Rules for linking a login to an employee record: the employee belongs to this organization,
/// has not left, and has no other login.
/// </summary>
public static class EmployeeLoginRules
{
    /// <summary>
    /// Loads the employee and checks they can be linked to the login.
    /// </summary>
    /// <param name="employees">The employee repository (scoped to the organization).</param>
    /// <param name="employeeId">The employee to link.</param>
    /// <param name="userId">The login being linked, or null for a new login.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>The employee, or the reason they cannot be linked.</returns>
    public static async Task<(Employee? Employee, string? Error)> CheckAsync(
        IEmployeeRepository employees, int employeeId, int? userId, CancellationToken cancellationToken)
    {
        var employee = await employees.GetByIdAsync(employeeId, cancellationToken);
        if (employee == null)
        {
            return (null, UserMessages.EmployeeNotFound);
        }

        if (employee.EmploymentStatus is EmploymentStatus.Resigned or EmploymentStatus.Terminated)
        {
            return (null, UserMessages.EmployeeHasLeft);
        }

        if (employee.UserId.HasValue && employee.UserId != userId)
        {
            return (null, UserMessages.EmployeeAlreadyHasLogin);
        }

        return (employee, null);
    }
}
