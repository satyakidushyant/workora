using MediatR;
using Workora.Application.Features.FieldTracking.DTOs;
using Workora.Shared.Responses;

namespace Workora.Application.Features.FieldTracking.Commands;

/// <summary>The signed-in employee claims a finished month's travel allowance as an expense claim, which then goes through the usual
/// manager and finance approval and is paid with payroll.</summary>
public sealed record ClaimMyTravelAllowanceCommand(int Year, int Month) : IRequest<ApiResponse<MyTravelAllowanceDto>>;
