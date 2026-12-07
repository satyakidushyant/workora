using Workora.Domain.Enums;

namespace Workora.Domain.Interfaces;

/// <summary>An employee, as the report builder lists them.</summary>
public sealed record ReportEmployeeRow(int CompanyId, string Code, string FirstName, string LastName, string Department, string Designation, string Branch,
    string? ManagerFirstName, string? ManagerLastName, Gender Gender, EmploymentType EmploymentType, EmploymentStatus Status, DateOnly HireDate,
    DateOnly? TerminationDate);

/// <summary>A leave request, as the report builder lists it.</summary>
public sealed record ReportLeaveRow(int CompanyId, string Code, string FirstName, string LastName, string Department, string Branch, string LeaveType,
    DateOnly StartDate, DateOnly EndDate, decimal Days, LeaveRequestStatus Status, DateTimeOffset AppliedAt);

/// <summary>A day's attendance, as the report builder lists it.</summary>
public sealed record ReportAttendanceRow(int CompanyId, string Code, string FirstName, string LastName, string Department, string Branch, DateOnly Date,
    AttendanceStatus Status, DateTimeOffset? CheckIn, DateTimeOffset? CheckOut, decimal WorkingHours, decimal OvertimeHours);

/// <summary>An overtime request, as the report builder lists it.</summary>
public sealed record ReportOvertimeRow(int CompanyId, string Code, string FirstName, string LastName, string Department, string Branch, DateOnly Date,
    TimeOnly Start, TimeOnly End, decimal Hours, OvertimeRequestStatus Status, decimal? PaidAmount);

/// <summary>A payslip of an approved or disbursed regular or off-cycle run, as the report builder lists it.</summary>
public sealed record ReportPayslipRow(int CompanyId, string Code, string Name, string Department, string Branch, int Year, int Month,
    decimal? PaidDays, decimal? LopDays, decimal Gross, decimal Deductions, decimal Net);
