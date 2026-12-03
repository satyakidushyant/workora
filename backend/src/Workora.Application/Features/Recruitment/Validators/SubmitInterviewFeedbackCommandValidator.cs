using FluentValidation;
using Workora.Application.Features.Recruitment.Commands;
using Workora.Shared.Constants.Messages;

namespace Workora.Application.Features.Recruitment.Validators;

/// <summary>Validates <see cref="SubmitInterviewFeedbackCommand"/>.</summary>
public class SubmitInterviewFeedbackCommandValidator : AbstractValidator<SubmitInterviewFeedbackCommand>
{
    /// <summary>Initializes a new instance of the <see cref="SubmitInterviewFeedbackCommandValidator"/> class.</summary>
    public SubmitInterviewFeedbackCommandValidator()
    {
        RuleFor(x => x.Result).IsInEnum().WithMessage(RecruitmentMessages.ResultIsRequired);
        RuleFor(x => x.Rating).InclusiveBetween(1, 5).WithMessage(RecruitmentMessages.RatingMustBeBetween1And);
        RuleFor(x => x.Feedback).NotEmpty().WithMessage(RecruitmentMessages.FeedbackCommentsAreRequired).MaximumLength(2000).WithMessage(RecruitmentMessages.TextTooLong);
    }
}
