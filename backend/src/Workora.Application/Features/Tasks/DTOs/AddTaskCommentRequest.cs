using FluentValidation;
using MediatR;

namespace Workora.Application.Features.Tasks.DTOs;

/// <summary>Body of the comment endpoint.</summary>
public record AddTaskCommentRequest(string Body);
