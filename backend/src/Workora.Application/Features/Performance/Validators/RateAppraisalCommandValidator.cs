using FluentValidation;
using Workora.Application.Features.Performance.Commands;
using Workora.Domain.Enums;
using Workora.Shared.Constants.Messages;

namespace Workora.Application.Features.Performance.Validators;

/// <summary>Validates <see cref="RateAppraisalCommand"/>.</summary>
public class RateAppraisalCommandValidator : AbstractValidator<RateAppraisalCommand>
{
    /// <summary>Initializes the rules.</summary>
    public RateAppraisalCommandValidator()
    {
        RuleFor(x => x.Rating).InclusiveBetween(1, 5).WithMessage(PerformanceMessages.ChooseRatingFrom1To5);
        RuleFor(x => x.Comments).NotEmpty().When(x => x.Step != AppraisalStep.Finalize).WithMessage(PerformanceMessages.WriteFewWordsWithRating);
        RuleFor(x => x.Comments).MaximumLength(4000);
    }
}
