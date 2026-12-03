using FluentValidation;
using Workora.Application.Features.Companies.Commands;
using Workora.Shared.Constants.Messages;

namespace Workora.Application.Features.Companies.Validators;

/// <summary>
/// Validator for <see cref="UploadCompanyLogoCommand"/>.
/// </summary>
public class UploadCompanyLogoCommandValidator : AbstractValidator<UploadCompanyLogoCommand>
{
    /// <summary>
    /// Initializes validation rules for <see cref="UploadCompanyLogoCommand"/>.
    /// </summary>
    public UploadCompanyLogoCommandValidator()
    {
        RuleFor(x => x.LogoUrl)
            .NotEmpty().WithMessage(CompanyMessages.LogoURLIsRequired)
            .MaximumLength(500).WithMessage(CompanyMessages.LogoURLMustNotExceed500);
    }
}
