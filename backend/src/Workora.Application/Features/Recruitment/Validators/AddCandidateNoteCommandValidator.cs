using FluentValidation;
using Workora.Application.Features.Recruitment.Commands;
using Workora.Shared.Constants.Messages;

namespace Workora.Application.Features.Recruitment.Validators;

/// <summary>Validates <see cref="AddCandidateNoteCommand"/>.</summary>
public class AddCandidateNoteCommandValidator : AbstractValidator<AddCandidateNoteCommand>
{
    /// <summary>Initializes a new instance of the <see cref="AddCandidateNoteCommandValidator"/> class.</summary>
    public AddCandidateNoteCommandValidator()
    {
        RuleFor(x => x.Body).NotEmpty().WithMessage(RecruitmentMessages.NoteIsRequired).MaximumLength(2000).WithMessage(RecruitmentMessages.TextTooLong);
    }
}
