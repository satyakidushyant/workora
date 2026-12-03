using FluentValidation;
using MediatR;
using Workora.Application.Features.Overtime.DTOs;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Overtime.Commands;

/// <summary>The signed-in employee asks for overtime on a day.</summary>
public record CreateOvertimeCommand(DateOnly OvertimeDate, TimeOnly StartTime, TimeOnly EndTime, string Reason)
    : IRequest<ApiResponse<OvertimeRequestDto>>;
