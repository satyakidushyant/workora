using MediatR;
using Workora.Application.Features.Overtime.DTOs;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Overtime.Commands;

/// <summary>The signed-in employee withdraws a pending request.</summary>
public record CancelOvertimeCommand(Guid Id) : IRequest<ApiResponse<OvertimeRequestDto>>;
