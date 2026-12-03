using FluentValidation;
using Workora.Application.Features.Recruitment.Commands;
using Workora.Shared.Constants.Messages;

namespace Workora.Application.Features.Recruitment.Validators;

/// <summary>
/// Validator for <see cref="CreateCandidateCommand"/>.
/// </summary>
public class CreateCandidateCommandValidator : AbstractValidator<CreateCandidateCommand>
{
    /// <summary>
    /// Initializes validation rules for candidate applications.
    /// </summary>
    public CreateCandidateCommandValidator()
    {
        RuleFor(x => x.JobPostingId).GreaterThan(0).WithMessage(RecruitmentMessages.ValidJobPostingIDIsRequired);
        RuleFor(x => x.FirstName).NotEmpty().MaximumLength(100).WithMessage(RecruitmentMessages.FirstNameIsRequired);
        RuleFor(x => x.LastName).NotEmpty().MaximumLength(100).WithMessage(RecruitmentMessages.LastNameIsRequired);
        RuleFor(x => x.Email).NotEmpty().EmailAddress().WithMessage(RecruitmentMessages.ValidEmailIsRequired);
    }
}
