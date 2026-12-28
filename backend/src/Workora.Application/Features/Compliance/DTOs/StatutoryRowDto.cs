using Workora.Application.Common.Security;

namespace Workora.Application.Features.Compliance.DTOs;

/// <summary>
/// One employee's statutory figures for a month, taken from their payslip.
/// </summary>
public record StatutoryRowDto(
    Guid PayslipId,
    Guid EmployeeId,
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
    decimal Tds,
    decimal EsiWages);
