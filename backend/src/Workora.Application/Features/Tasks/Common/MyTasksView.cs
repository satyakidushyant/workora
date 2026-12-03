using FluentValidation;
using MediatR;

namespace Workora.Application.Features.Tasks.Common;

/// <summary>Which of the caller's tasks.</summary>
public enum MyTasksView
{
    /// <summary>Given to me (my own included).</summary>
    Assigned = 1,

    /// <summary>I gave to other people.</summary>
    Created = 2
}
