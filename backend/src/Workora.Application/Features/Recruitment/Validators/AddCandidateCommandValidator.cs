using FluentValidation;
using Workora.Application.Features.Recruitment.Commands;
using Workora.Shared.Constants.Messages;

namespace Workora.Application.Features.Recruitment.Validators;

/// <summary>Validates <see cref="AddCandidateCommand"/>.</summary>
public class AddCandidateCommandValidator : AbstractValidator<AddCandidateCommand>
{
    /// <summary>Initializes a new instance of the <see cref="AddCandidateCommandValidator"/> class.</summary>
    public AddCandidateCommandValidator()
    {
        RuleFor(x => x.JobPostingId).GreaterThan(0).WithMessage(RecruitmentMessages.ValidJobPostingIDIsRequired);
        RuleFor(x => x.FirstName).NotEmpty().WithMessage(RecruitmentMessages.FirstNameIsRequired).MaximumLength(100).WithMessage(RecruitmentMessages.TextTooLong);
        RuleFor(x => x.LastName).NotEmpty().WithMessage(RecruitmentMessages.LastNameIsRequired).MaximumLength(100).WithMessage(RecruitmentMessages.TextTooLong);
        RuleFor(x => x.Email).NotEmpty().EmailAddress().MaximumLength(255).WithMessage(RecruitmentMessages.ValidEmailIsRequired);
        RuleFor(x => x.Phone).MaximumLength(50).WithMessage(RecruitmentMessages.TextTooLong);
        RuleFor(x => x.Source).MaximumLength(100).WithMessage(RecruitmentMessages.TextTooLong);
        RuleFor(x => x.ResumeUrl).MaximumLength(500).WithMessage(RecruitmentMessages.TextTooLong)
            .Must(u => string.IsNullOrWhiteSpace(u) || u.Trim().StartsWith("http://", StringComparison.OrdinalIgnoreCase) || u.Trim().StartsWith("https://", StringComparison.OrdinalIgnoreCase))
            .WithMessage(RecruitmentMessages.ResumeLinkInvalid);
    }
}
