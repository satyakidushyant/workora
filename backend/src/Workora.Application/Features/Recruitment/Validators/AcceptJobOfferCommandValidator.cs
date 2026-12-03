using FluentValidation;
using Workora.Application.Features.Recruitment.Commands;
using Workora.Shared.Constants.Messages;

namespace Workora.Application.Features.Recruitment.Validators;

/// <summary>
/// Validator for <see cref="AcceptJobOfferCommand"/>.
/// </summary>
public class AcceptJobOfferCommandValidator : AbstractValidator<AcceptJobOfferCommand>
{
    /// <summary>
    /// Initializes validation rules for <see cref="AcceptJobOfferCommand"/>.
    /// </summary>
    public AcceptJobOfferCommandValidator()
    {
        RuleFor(x => x.Id).GreaterThan(0).WithMessage(RecruitmentMessages.ValidIdIsRequired);
    }
}
