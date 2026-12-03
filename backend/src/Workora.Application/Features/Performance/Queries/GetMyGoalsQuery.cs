using FluentValidation;
using MediatR;
using Workora.Application.Features.Performance.DTOs;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Performance.Queries;

/// <summary>The caller's own goals.</summary>
public record GetMyGoalsQuery : IRequest<ApiResponse<IReadOnlyList<GoalDto>>>;
