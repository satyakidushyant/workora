namespace Workora.Application.Features.Overtime.DTOs;

/// <summary>
/// The overtime pay register of a company for a month: approved overtime worked in the month, by employee, with what
/// payroll has paid and what still waits for a payroll run.
/// </summary>
/// <param name="Year">The year.</param>
/// <param name="Month">The month (1-12).</param>
/// <param name="ApprovedHours">Approved hours worked in the month.</param>
/// <param name="PaidHours">Of those, hours paid by an approved payroll.</param>
/// <param name="PaidAmount">What payroll paid for them.</param>
/// <param name="AwaitingHours">Approved hours not yet paid.</param>
/// <param name="PendingRequests">Requests in the month still waiting for approval (not in the register).</param>
/// <param name="Rows">One row per employee, by name.</param>
public record OvertimeRegisterDto(
    int Year,
    int Month,
    decimal ApprovedHours,
    decimal PaidHours,
    decimal PaidAmount,
    decimal AwaitingHours,
    int PendingRequests,
    IReadOnlyList<OvertimeRegisterRowDto> Rows);

/// <summary>An employee's approved overtime in the month.</summary>
public record OvertimeRegisterRowDto(
    Guid EmployeeId,
    string EmployeeCode,
    string EmployeeName,
    string? DepartmentName,
    decimal Hours,
    decimal PaidHours,
    decimal PaidAmount,
    decimal AwaitingHours,
    IReadOnlyList<OvertimeRegisterLineDto> Lines);

/// <summary>One approved request: when, how long, and the payroll month that paid it, if any.</summary>
public record OvertimeRegisterLineDto(
    Guid Id,
    DateOnly Date,
    TimeOnly StartTime,
    TimeOnly EndTime,
    decimal Hours,
    decimal? Amount,
    Guid? PayrollRunId,
    int? PaidInMonth,
    int? PaidInYear);
