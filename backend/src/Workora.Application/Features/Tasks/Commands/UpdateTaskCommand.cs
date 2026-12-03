using FluentValidation;
using MediatR;
using Workora.Application.Features.Tasks.DTOs;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Tasks.Commands;

/// <summary>Changes an open task (and maybe its assignee).</summary>
public record UpdateTaskCommand : TaskFields, IRequest<ApiResponse<TaskDetailDto>>
{
    /// <summary>The task (from the route).</summary>
    public int Id { get; init; }
}
