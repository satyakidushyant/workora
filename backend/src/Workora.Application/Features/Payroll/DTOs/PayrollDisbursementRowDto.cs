namespace Workora.Application.Features.Payroll.DTOs;

/// <summary>
/// One bank transfer.
/// </summary>
public record PayrollDisbursementRowDto(
    string EmployeeCode,
    string EmployeeName,
    decimal Amount,
    string? AccountHolderName,
    string? BankName,
    string? AccountNumber,
    string? BranchCode);
