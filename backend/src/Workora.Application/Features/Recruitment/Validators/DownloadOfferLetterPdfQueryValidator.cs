using FluentValidation;
using Workora.Application.Features.Recruitment.Queries;
using Workora.Shared.Constants.Messages;

namespace Workora.Application.Features.Recruitment.Validators;

/// <summary>Validates <see cref="DownloadOfferLetterPdfQuery"/>.</summary>
public class DownloadOfferLetterPdfQueryValidator : AbstractValidator<DownloadOfferLetterPdfQuery>
{
    /// <summary>Initializes a new instance of the <see cref="DownloadOfferLetterPdfQueryValidator"/> class.</summary>
    public DownloadOfferLetterPdfQueryValidator()
    {
        RuleFor(x => x.Token).NotEmpty().WithMessage(RecruitmentMessages.TokenIsRequired).MaximumLength(200).WithMessage(RecruitmentMessages.OfferLinkInvalid);
    }
}
