using Workora.Domain.Entities;
using Workora.Domain.Enums;
using Workora.Domain.Interfaces;
using Workora.Shared.Constants.Messages;

namespace Workora.Application.Features.Shifts.Common;

/// <summary>
/// Rules shared by single, bulk and swap shift assignment.
/// </summary>
public static class ShiftPlacement
{
    /// <summary>
    /// Returns why the employee cannot be given the shift from <paramref name="from"/>, or <c>null</c> when allowed.
    /// </summary>
    public static string? CheckEligible(Employee employee, Shift shift, DateOnly from)
    {
        var name = $"{employee.FirstName} {employee.LastName}".Trim();
        if (employee.EmploymentStatus is EmploymentStatus.Resigned or EmploymentStatus.Terminated)
        {
            return string.Format(ShiftMessages.HasLeftCompanyFormat, name);
        }

        if (employee.CompanyId != shift.CompanyId)
        {
            return string.Format(ShiftMessages.WorksForAnotherCompanyThanThisFormat, name);
        }

        if (from < employee.HireDate)
        {
            return string.Format(ShiftMessages.JoinsOnStartShiftOnOrFormat, name, employee.HireDate);
        }

        return null;
    }

    /// <summary>
    /// Gives the employee <paramref name="shiftId"/> from <paramref name="from"/>: a running assignment ends the day
    /// before, and one that would only start later is cancelled. Call <c>SaveChangesAsync</c> afterwards.
    /// </summary>
    public static async Task PlaceAsync(
        IShiftRepository repository,
        int employeeId,
        int shiftId,
        DateOnly from,
        DateOnly? to,
        CancellationToken cancellationToken)
    {
        var open = await repository.GetOpenAssignmentsAsync(employeeId, from, cancellationToken);
        foreach (var assignment in open)
        {
            if (to.HasValue && assignment.EffectiveFrom > to.Value)
            {
                continue;
            }

            if (assignment.EffectiveFrom >= from)
            {
                assignment.Cancel();
            }
            else
            {
                assignment.EndAssignment(from.AddDays(-1));
            }
        }

        await repository.AssignShiftAsync(EmployeeShiftAssignment.Create(employeeId, shiftId, from, to), cancellationToken);
    }
}
