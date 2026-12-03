using FluentValidation;
using MediatR;
using Workora.Application.Features.Tasks.DTOs;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Tasks.Queries;

/// <summary>A task with its comments.</summary>
public record GetTaskQuery(int Id) : IRequest<ApiResponse<TaskDetailDto>>;
