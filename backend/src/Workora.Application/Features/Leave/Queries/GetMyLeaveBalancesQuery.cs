using MediatR;
using Workora.Application.Features.Leave.DTOs;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Leave.Queries;

/// <summary>
/// Query to retrieve leave balances for the currently authenticated employee: of leave year <paramref name="Year"/>,
/// else of the leave year <paramref name="Date"/> falls in, else of the current one.
/// </summary>
public record GetMyLeaveBalancesQuery(int Year = 0, DateOnly? Date = null) : IRequest<ApiResponse<IReadOnlyList<LeaveBalanceDto>>>;
