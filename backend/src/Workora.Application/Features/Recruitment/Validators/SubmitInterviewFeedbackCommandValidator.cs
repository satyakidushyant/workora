using FluentValidation;
using Workora.Application.Features.Recruitment.Commands;
using Workora.Shared.Constants.Messages;

namespace Workora.Application.Features.Recruitment.Validators;

/// <summary>
/// Validator for <see cref="SubmitInterviewFeedbackCommand"/>.
/// </summary>
public class SubmitInterviewFeedbackCommandValidator : AbstractValidator<SubmitInterviewFeedbackCommand>
{
    /// <summary>
    /// Initializes validation rules for interview feedback.
    /// </summary>
    public SubmitInterviewFeedbackCommandValidator()
    {
        RuleFor(x => x.Id).GreaterThan(0).WithMessage(RecruitmentMessages.ValidInterviewIDIsRequired);
        RuleFor(x => x.Feedback).NotEmpty().WithMessage(RecruitmentMessages.FeedbackCommentsAreRequired);
        RuleFor(x => x.Rating).InclusiveBetween(1, 5).WithMessage(RecruitmentMessages.RatingMustBeBetween1And);
    }
}
