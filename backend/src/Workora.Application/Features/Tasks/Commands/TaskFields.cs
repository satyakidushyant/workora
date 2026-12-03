using FluentValidation;
using MediatR;
using Workora.Domain.Enums;

namespace Workora.Application.Features.Tasks.Commands;

/// <summary>Details of a task as entered.</summary>
public abstract record TaskFields
{
    /// <summary>Title.</summary>
    public string Title { get; init; } = string.Empty;

    /// <summary>Details.</summary>
    public string? Description { get; init; }

    /// <summary>Priority.</summary>
    public TaskPriority Priority { get; init; } = TaskPriority.Medium;

    /// <summary>Due date.</summary>
    public DateOnly DueDate { get; init; }

    /// <summary>Who does it; empty for the caller.</summary>
    public int? AssigneeId { get; init; }
}
