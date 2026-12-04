namespace Workora.Domain.Interfaces;

/// <summary>Payslip totals of one department in one approved payroll period.</summary>
public sealed record ReportPayrollEntry(
    int CompanyId,
    int Year,
    int Month,
    string DepartmentName,
    int Employees,
    decimal Gross,
    decimal Deductions,
    decimal Net);
