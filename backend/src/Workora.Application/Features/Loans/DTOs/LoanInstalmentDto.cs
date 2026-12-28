namespace Workora.Application.Features.Loans.DTOs;

/// <summary>
/// One instalment of a loan; <see cref="SettledOn"/> is set when the loan was closed early before it was recovered.
/// </summary>
public record LoanInstalmentDto(int InstallmentNumber, DateOnly DueDate, decimal Amount, bool IsPaid, DateTimeOffset? PaidAt, Guid? PayrollRunId, DateOnly? SettledOn);
