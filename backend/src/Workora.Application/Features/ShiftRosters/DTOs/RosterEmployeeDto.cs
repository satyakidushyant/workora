using Workora.Domain.Entities;

namespace Workora.Application.Features.ShiftRosters.DTOs;

/// <summary>An employee on a roster.</summary>
/// <param name="Id">The employee's roster assignment.</param>
/// <param name="EmployeeId">The employee.</param>
/// <param name="EmployeeUuid">The employee's id in links.</param>
/// <param name="EmployeeCode">The employee code.</param>
/// <param name="EmployeeName">The employee's full name.</param>
/// <param name="DepartmentName">The employee's department.</param>
/// <param name="StartDate">The first day on the roster.</param>
/// <param name="StartDay">The cycle day (from 1) worked on the start date.</param>
/// <param name="EndDate">The last day on the roster, if set.</param>
/// <param name="FilledUntil">The last day the shifts are written out to.</param>
public record RosterEmployeeDto(int Id, int EmployeeId, Guid EmployeeUuid, string EmployeeCode, string EmployeeName, string? DepartmentName,
    DateOnly StartDate, int StartDay, DateOnly? EndDate, DateOnly FilledUntil)
{
    /// <summary>Maps an assignment loaded with its employee and department.</summary>
    public static RosterEmployeeDto From(EmployeeRoster r) => new(r.Id, r.EmployeeId, r.Employee.Uuid, r.Employee.EmployeeCode,
        $"{r.Employee.FirstName} {r.Employee.LastName}".Trim(), r.Employee.Department?.Name, r.StartDate, r.StartDayIndex + 1, r.EndDate,
        r.FilledUntil);
}
