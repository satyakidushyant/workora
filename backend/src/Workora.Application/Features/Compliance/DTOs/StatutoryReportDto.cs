using Workora.Application.Common.Security;
using Workora.Domain.Enums;

namespace Workora.Application.Features.Compliance.DTOs;

/// <summary>
/// One employee's statutory figures for a month, taken from their payslip.
/// </summary>
public record StatutoryRowDto(
    int PayslipId,
    int EmployeeId,
    string EmployeeCode,
    string EmployeeName,
    [property: SensitiveData] string? Pan,
    string? Uan,
    string? EsicNumber,
    int PaidDays,
    int DaysInMonth,
    DateOnly? LastWorkingDay,
    decimal GrossWages,
    decimal EpfWages,
    decimal EpsWages,
    decimal PfEmployee,
    decimal PfEmployerEps,
    decimal PfEmployerDifference,
    decimal EsiEmployee,
    decimal EsiEmployer,
    decimal ProfessionalTax,
    decimal Tds);

/// <summary>
/// A month's statutory dues from the company's approved payroll.
/// </summary>
public record StatutoryReportDto(
    int Month,
    int Year,
    int? PayrollRunId,
    PayrollStatus? PayrollStatus,
    bool IsFinal,
    int EmployeeCount,
    int PfMembers,
    int EsiMembers,
    decimal PfEmployee,
    decimal PfEmployerEps,
    decimal PfEmployerDifference,
    decimal EsiEmployee,
    decimal EsiEmployer,
    decimal ProfessionalTax,
    decimal Tds,
    decimal TotalRemittance,
    int MissingUan,
    int MissingEsicNumber,
    int MissingPan,
    IReadOnlyList<StatutoryRowDto> Rows);
