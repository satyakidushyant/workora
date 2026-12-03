using FluentValidation;
using MediatR;
using Workora.Application.Features.Overtime.DTOs;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Overtime.Commands;

/// <summary>A reviewer approves (optionally with a comment) or rejects (with a reason).</summary>
public record ReviewOvertimeCommand(int Id, bool Approve, string? Comments) : IRequest<ApiResponse<OvertimeRequestDto>>;
