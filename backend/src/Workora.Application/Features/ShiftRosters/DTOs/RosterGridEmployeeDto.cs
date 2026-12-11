namespace Workora.Application.Features.ShiftRosters.DTOs;

/// <summary>An employee's row in the roster grid.</summary>
/// <param name="EmployeeId">The employee.</param>
/// <param name="EmployeeUuid">The employee's id in links.</param>
/// <param name="EmployeeCode">The employee code.</param>
/// <param name="EmployeeName">The employee's full name.</param>
/// <param name="DepartmentName">The employee's department.</param>
/// <param name="RosterName">The roster covering most of the month (the latest on a tie); null when none.</param>
/// <param name="Cells">One cell per day of the month.</param>
public record RosterGridEmployeeDto(int EmployeeId, Guid EmployeeUuid, string EmployeeCode, string EmployeeName, string? DepartmentName,
    string? RosterName, List<RosterGridCellDto> Cells);
