using FluentValidation;
using Workora.Application.Features.Recruitment.Commands;
using Workora.Domain.Enums;
using Workora.Shared.Constants.Messages;

namespace Workora.Application.Features.Recruitment.Validators;

/// <summary>Validates <see cref="MoveCandidateCommand"/>.</summary>
public class MoveCandidateCommandValidator : AbstractValidator<MoveCandidateCommand>
{
    /// <summary>Initializes a new instance of the <see cref="MoveCandidateCommandValidator"/> class.</summary>
    public MoveCandidateCommandValidator()
    {
        RuleFor(x => x.Move).IsInEnum();
        RuleFor(x => x.Reason).Must(r => !string.IsNullOrWhiteSpace(r)).When(x => x.Move == CandidateMove.Reject)
            .WithMessage(RecruitmentMessages.ReasonIsRequired);
        RuleFor(x => x.Reason).MaximumLength(500).WithMessage(RecruitmentMessages.TextTooLong);
    }
}
