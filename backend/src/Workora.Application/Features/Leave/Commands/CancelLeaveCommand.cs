using AutoMapper;
using MediatR;
using Workora.Application.Features.Leave.DTOs;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Leave.Commands;

/// <summary>
/// Command to cancel a leave request.
/// </summary>
public record CancelLeaveCommand(int Id) : IRequest<ApiResponse<LeaveRequestDto>>;
