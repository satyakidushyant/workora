using MediatR;
using Workora.Application.Features.Leave.DTOs;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Leave.Queries;

/// <summary>
/// Query to retrieve leave balances for the currently authenticated employee.
/// </summary>
public record GetMyLeaveBalancesQuery(int Year = 0) : IRequest<ApiResponse<IReadOnlyList<LeaveBalanceDto>>>;
