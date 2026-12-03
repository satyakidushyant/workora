using FluentValidation;
using Workora.Application.Features.Recruitment.Commands;
using Workora.Shared.Constants.Messages;

namespace Workora.Application.Features.Recruitment.Validators;

/// <summary>Validates <see cref="MoveJobPostingCommand"/>.</summary>
public class MoveJobPostingCommandValidator : AbstractValidator<MoveJobPostingCommand>
{
    /// <summary>Initializes a new instance of the <see cref="MoveJobPostingCommandValidator"/> class.</summary>
    public MoveJobPostingCommandValidator()
    {
        RuleFor(x => x.Move).IsInEnum();
    }
}
