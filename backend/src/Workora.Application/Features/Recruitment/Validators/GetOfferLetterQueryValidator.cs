using FluentValidation;
using Workora.Application.Features.Recruitment.Queries;
using Workora.Shared.Constants.Messages;

namespace Workora.Application.Features.Recruitment.Validators;

/// <summary>Validates <see cref="GetOfferLetterQuery"/>.</summary>
public class GetOfferLetterQueryValidator : AbstractValidator<GetOfferLetterQuery>
{
    /// <summary>Initializes a new instance of the <see cref="GetOfferLetterQueryValidator"/> class.</summary>
    public GetOfferLetterQueryValidator()
    {
        RuleFor(x => x.Token).NotEmpty().WithMessage(RecruitmentMessages.TokenIsRequired).MaximumLength(200).WithMessage(RecruitmentMessages.OfferLinkInvalid);
    }
}
