using FluentValidation;
using MediatR;
using Workora.Application.Features.Performance.Commands;
using Workora.Application.Features.Performance.Common;

namespace Workora.Application.Features.Performance.Validators;

/// <summary>Validates <see cref="RateAppraisalCommand"/>.</summary>
public class RateAppraisalCommandValidator : AbstractValidator<RateAppraisalCommand>
{
    /// <summary>Initializes the rules.</summary>
    public RateAppraisalCommandValidator()
    {
        RuleFor(x => x.Rating).InclusiveBetween(1, 5).WithMessage("Choose a rating from 1 to 5.");
        RuleFor(x => x.Comments).NotEmpty().When(x => x.Step != AppraisalStep.Finalize).WithMessage("Write a few words with the rating.");
        RuleFor(x => x.Comments).MaximumLength(4000);
    }
}
