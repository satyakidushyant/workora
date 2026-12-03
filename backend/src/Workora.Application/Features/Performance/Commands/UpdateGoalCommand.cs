using FluentValidation;
using MediatR;
using Workora.Application.Features.Performance.DTOs;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Performance.Commands;

/// <summary>Changes a goal.</summary>
public record UpdateGoalCommand : GoalFields, IRequest<ApiResponse<GoalDto>>
{
    /// <summary>Goal.</summary>
    public int Id { get; init; }
}
