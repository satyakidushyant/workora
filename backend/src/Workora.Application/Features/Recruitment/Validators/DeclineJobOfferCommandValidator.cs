using FluentValidation;
using Workora.Application.Features.Recruitment.Commands;
using Workora.Shared.Constants.Messages;

namespace Workora.Application.Features.Recruitment.Validators;

/// <summary>
/// Validator for <see cref="DeclineJobOfferCommand"/>.
/// </summary>
public class DeclineJobOfferCommandValidator : AbstractValidator<DeclineJobOfferCommand>
{
    /// <summary>
    /// Initializes validation rules for <see cref="DeclineJobOfferCommand"/>.
    /// </summary>
    public DeclineJobOfferCommandValidator()
    {
        RuleFor(x => x.Id).GreaterThan(0).WithMessage(RecruitmentMessages.ValidIdIsRequired);
    }
}
