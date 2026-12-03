namespace Workora.Application.Features.Compliance.DTOs;

/// <summary>
/// Gross pay and tax deducted for one month of a financial year.
/// </summary>
public record TdsMonthDto(int Month, int Year, bool HasPayslip, decimal Gross, decimal Tds);
