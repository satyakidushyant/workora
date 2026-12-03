using FluentValidation;
using MediatR;

namespace Workora.Application.Features.Performance.Commands;

/// <summary>Title, details and date of a goal.</summary>
public abstract record GoalFields
{
    /// <summary>Title.</summary>
    public string Title { get; init; } = string.Empty;

    /// <summary>Details.</summary>
    public string? Description { get; init; }

    /// <summary>By when.</summary>
    public DateOnly TargetDate { get; init; }
}
