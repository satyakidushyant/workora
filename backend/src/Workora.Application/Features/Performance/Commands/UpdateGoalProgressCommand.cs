using FluentValidation;
using MediatR;
using Workora.Application.Features.Performance.DTOs;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Performance.Commands;

/// <summary>Records progress on a goal.</summary>
public record UpdateGoalProgressCommand(int Id, int Progress, string? Note) : IRequest<ApiResponse<GoalDto>>;
