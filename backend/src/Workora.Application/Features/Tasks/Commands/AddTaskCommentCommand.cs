using FluentValidation;
using MediatR;
using Workora.Application.Features.Tasks.DTOs;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Tasks.Commands;

/// <summary>Adds a comment.</summary>
public record AddTaskCommentCommand(int Id, string Body) : IRequest<ApiResponse<TaskDetailDto>>;
