using Workora.Domain.Enums;

namespace Workora.Domain.Interfaces;

/// <summary>The company that issued a payroll run, as printed on its payslips.</summary>
public sealed record PayslipIssuer(string Name, string? Address, string? Email, string? Phone, string? Website, string? TaxId, string? RegistrationNumber,
    string? LogoFileKey, string Currency, string? Tan = null, string? Gstin = null, string? PfEstablishmentCode = null, string? EsicEmployerCode = null);

/// <summary>A payroll run whose payslips are being printed.</summary>
public sealed record PayslipArchiveRun(int Id, Guid Uuid, int CompanyId, int PeriodYear, int PeriodMonth, PayrollStatus Status, PayrollRunType RunType, string? Reason,
    PayslipIssuer Issuer);

/// <summary>A line of a payslip.</summary>
public sealed record PayslipArchiveLine(string Name, ComponentType Type, decimal Amount);

/// <summary>A payslip with the employee's details.</summary>
public sealed record PayslipArchiveSlip(string EmployeeCode, string EmployeeName, string? Designation, string? Department, DateOnly? JoiningDate,
    decimal? PaidDays, decimal? LopDays, decimal Gross, decimal Deductions, decimal Net, PaymentStatus PaymentStatus, DateTimeOffset? PaymentDate,
    IReadOnlyList<PayslipArchiveLine> Lines);

/// <summary>Reads a run's payslips for printing (FR-28.4).</summary>
public interface IPayslipArchiveReader
{
    /// <summary>The run and its company, or null when the caller cannot see it.</summary>
    Task<PayslipArchiveRun?> RunAsync(int runId, CancellationToken cancellationToken = default);

    /// <summary>The run's payslips, by employee code; only <paramref name="employeeId"/>'s when given.</summary>
    Task<IReadOnlyList<PayslipArchiveSlip>> PayslipsAsync(int runId, int? employeeId = null, CancellationToken cancellationToken = default);
}
