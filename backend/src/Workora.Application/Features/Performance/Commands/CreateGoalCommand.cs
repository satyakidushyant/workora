using FluentValidation;
using MediatR;
using Workora.Application.Features.Performance.DTOs;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Performance.Commands;

/// <summary>Sets a goal (for the caller when no employee is given).</summary>
public record CreateGoalCommand : GoalFields, IRequest<ApiResponse<GoalDto>>
{
    /// <summary>Whose goal; empty for the caller.</summary>
    public int? EmployeeId { get; init; }
}
