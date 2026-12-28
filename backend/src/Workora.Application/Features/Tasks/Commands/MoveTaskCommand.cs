using MediatR;
using Workora.Application.Features.Tasks.DTOs;
using Workora.Domain.Enums;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Tasks.Commands;

/// <summary>Moves a task, with an optional comment (required when sending back).</summary>
public record MoveTaskCommand(Guid Id, TaskMove Move, string? Comment) : IRequest<ApiResponse<TaskDetailDto>>;
