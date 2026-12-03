using FluentValidation;
using Workora.Application.Features.Recruitment.Commands;
using Workora.Shared.Constants.Messages;

namespace Workora.Application.Features.Recruitment.Validators;

/// <summary>
/// Validator for <see cref="SendJobOfferCommand"/>.
/// </summary>
public class SendJobOfferCommandValidator : AbstractValidator<SendJobOfferCommand>
{
    /// <summary>
    /// Initializes validation rules for <see cref="SendJobOfferCommand"/>.
    /// </summary>
    public SendJobOfferCommandValidator()
    {
        RuleFor(x => x.Id).GreaterThan(0).WithMessage(RecruitmentMessages.ValidIdIsRequired);
    }
}
