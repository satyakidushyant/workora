using FluentValidation;
using MediatR;
using Workora.Application.Features.Tasks.Common;
using Workora.Application.Features.Tasks.DTOs;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Tasks.Queries;

/// <summary>The caller's tasks.</summary>
public record GetMyTasksQuery(MyTasksView View) : IRequest<ApiResponse<IReadOnlyList<TaskDto>>>;
