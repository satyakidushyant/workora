using FluentValidation;
using Workora.Application.Features.Recruitment.Commands;
using Workora.Shared.Constants.Messages;

namespace Workora.Application.Features.Recruitment.Validators;

/// <summary>Validates <see cref="RespondToOfferCommand"/>.</summary>
public class RespondToOfferCommandValidator : AbstractValidator<RespondToOfferCommand>
{
    /// <summary>Initializes a new instance of the <see cref="RespondToOfferCommandValidator"/> class.</summary>
    public RespondToOfferCommandValidator()
    {
        RuleFor(x => x.Token).NotEmpty().WithMessage(RecruitmentMessages.TokenIsRequired).MaximumLength(200).WithMessage(RecruitmentMessages.OfferLinkInvalid);
        RuleFor(x => x.Reason).MaximumLength(500).WithMessage(RecruitmentMessages.TextTooLong);
    }
}
