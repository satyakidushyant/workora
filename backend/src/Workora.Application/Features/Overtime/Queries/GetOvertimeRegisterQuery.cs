using MediatR;
using Workora.Application.Features.Overtime.DTOs;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Overtime.Queries;

/// <summary>The active company's overtime pay register for a month.</summary>
public record GetOvertimeRegisterQuery(int Year, int Month) : IRequest<ApiResponse<OvertimeRegisterDto>>;
