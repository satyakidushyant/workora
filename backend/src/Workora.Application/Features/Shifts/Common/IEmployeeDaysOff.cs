using Workora.Domain.Entities;

namespace Workora.Application.Features.Shifts.Common;

/// <summary>
/// Each employee's weekly days off. On a day an employee is on a rotating roster, the day is off when the roster's cycle day has no
/// shift; on other days it is the weekly off of the employee's branch (or the company's). Holidays are not included.
/// </summary>
public interface IEmployeeDaysOff
{
    /// <summary>
    /// Reads what is needed for the employees between <paramref name="from"/> and <paramref name="to"/> and returns a check of
    /// (employee id, date). An employee not in <paramref name="employees"/> is never off.
    /// </summary>
    Task<Func<int, DateOnly, bool>> ForAsync(int companyId, IReadOnlyCollection<Employee> employees, DateOnly from, DateOnly to,
        CancellationToken cancellationToken);
}
