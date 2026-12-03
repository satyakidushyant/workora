using FluentValidation;
using Workora.Application.Features.Recruitment.Commands;
using Workora.Shared.Constants.Messages;

namespace Workora.Application.Features.Recruitment.Validators;

/// <summary>Validates <see cref="UpdateCandidateCommand"/>.</summary>
public class UpdateCandidateCommandValidator : AbstractValidator<UpdateCandidateCommand>
{
    /// <summary>Initializes a new instance of the <see cref="UpdateCandidateCommandValidator"/> class.</summary>
    public UpdateCandidateCommandValidator()
    {
        RuleFor(x => x.Id).GreaterThan(0);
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
