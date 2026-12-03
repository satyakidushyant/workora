using FluentValidation;
using Workora.Application.Features.Tasks.Commands;
using Workora.Domain.Enums;
using Workora.Shared.Constants.Messages;

namespace Workora.Application.Features.Tasks.Validators;

/// <summary>Validates <see cref="MoveTaskCommand"/>.</summary>
public class MoveTaskCommandValidator : AbstractValidator<MoveTaskCommand>
{
    /// <summary>Initializes the rules.</summary>
    public MoveTaskCommandValidator()
    {
        RuleFor(x => x.Move).IsInEnum();
        RuleFor(x => x.Comment).NotEmpty().When(x => x.Move == TaskMove.SendBack).WithMessage(TaskMessages.SayWhatStillNeedsDoing);
        RuleFor(x => x.Comment).MaximumLength(2000);
    }
}
