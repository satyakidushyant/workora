using Workora.Domain.Enums;

namespace Workora.Application.Features.Compliance.DTOs;

/// <summary>
/// A month's statutory dues from the company's approved payroll.
/// </summary>
public record StatutoryReportDto(
    int Month,
    int Year,
    Guid? PayrollRunId,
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
