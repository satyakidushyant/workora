using FluentValidation;
using MediatR;

namespace Workora.Application.Features.Performance.Commands;

/// <summary>Name and dates of a cycle.</summary>
public abstract record CycleFields
{
    /// <summary>Name, for example "H2 2026".</summary>
    public string Name { get; init; } = string.Empty;

    /// <summary>First day reviewed.</summary>
    public DateOnly PeriodStart { get; init; }

    /// <summary>Last day reviewed.</summary>
    public DateOnly PeriodEnd { get; init; }

    /// <summary>When reviews should be done.</summary>
    public DateOnly DueDate { get; init; }
}
