using FluentValidation;
using MediatR;

namespace Workora.Application.Features.Performance.Common;

/// <summary>Steps on a review.</summary>
public enum AppraisalStep
{
    /// <summary>The employee's self review.</summary>
    SelfReview = 1,

    /// <summary>The manager's review.</summary>
    ManagerReview = 2,

    /// <summary>HR's final rating.</summary>
    Finalize = 3
}
