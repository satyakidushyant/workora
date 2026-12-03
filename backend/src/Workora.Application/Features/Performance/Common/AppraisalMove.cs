using FluentValidation;
using MediatR;

namespace Workora.Application.Features.Performance.Common;

/// <summary>HR-only moves on a review.</summary>
public enum AppraisalMove
{
    /// <summary>Go on without the self review.</summary>
    SkipSelfReview = 1,

    /// <summary>Give the manager review back for another look.</summary>
    ReturnToManager = 2
}
