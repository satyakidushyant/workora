using FluentValidation;
using MediatR;
using Workora.Application.Features.Performance.DTOs;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Performance.Commands;

/// <summary>Drops a goal.</summary>
public record CancelGoalCommand(int Id) : IRequest<ApiResponse<GoalDto>>;
