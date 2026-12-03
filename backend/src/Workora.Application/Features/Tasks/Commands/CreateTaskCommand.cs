using FluentValidation;
using MediatR;
using Workora.Application.Features.Tasks.DTOs;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Tasks.Commands;

/// <summary>Creates a task.</summary>
public record CreateTaskCommand : TaskFields, IRequest<ApiResponse<TaskDetailDto>>;
