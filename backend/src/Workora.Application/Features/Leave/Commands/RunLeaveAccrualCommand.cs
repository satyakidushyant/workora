using MediatR;
using Workora.Application.Features.Leave.DTOs;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Leave.Commands;

/// <summary>
/// Credits the active company's monthly leave and carries unused days into the year now, instead of waiting for the
/// daily run.
/// </summary>
public sealed record RunLeaveAccrualCommand : IRequest<ApiResponse<LeaveAccrualResultDto>>;
