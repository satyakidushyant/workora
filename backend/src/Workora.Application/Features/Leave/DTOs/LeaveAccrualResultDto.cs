namespace Workora.Application.Features.Leave.DTOs;

/// <summary>
/// What a leave accrual run did for a company.
/// </summary>
/// <param name="Year">The year credited.</param>
/// <param name="BalancesCredited">Balances given their monthly credit.</param>
/// <param name="DaysCredited">Days credited in all.</param>
/// <param name="BalancesCarried">Balances that received days from the previous year.</param>
/// <param name="DaysCarried">Days carried forward in all.</param>
public sealed record LeaveAccrualResultDto(int Year, int BalancesCredited, decimal DaysCredited, int BalancesCarried, decimal DaysCarried);
