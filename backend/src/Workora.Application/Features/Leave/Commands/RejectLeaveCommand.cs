using AutoMapper;
using MediatR;
using Workora.Application.Features.Leave.DTOs;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Leave.Commands;

/// <summary>
/// Command to reject a pending leave request.
/// </summary>
public record RejectLeaveCommand(
    int Id,
    string? Comments = null) : IRequest<ApiResponse<LeaveRequestDto>>;
