namespace Workora.Application.Features.Loans.DTOs;

/// <summary>
/// One instalment of a loan.
/// </summary>
public record LoanInstalmentDto(int InstallmentNumber, DateOnly DueDate, decimal Amount, bool IsPaid, DateTimeOffset? PaidAt, int? PayrollRunId);
