using FluentValidation;
using MediatR;
using Workora.Application.Features.Tasks.Commands;
using Workora.Application.Features.Tasks.Common;

namespace Workora.Application.Features.Tasks.Validators;

/// <summary>Validates <see cref="MoveTaskCommand"/>.</summary>
public class MoveTaskCommandValidator : AbstractValidator<MoveTaskCommand>
{
    /// <summary>Initializes the rules.</summary>
    public MoveTaskCommandValidator()
    {
        RuleFor(x => x.Move).IsInEnum();
        RuleFor(x => x.Comment).NotEmpty().When(x => x.Move == TaskMove.SendBack).WithMessage("Say what still needs doing.");
        RuleFor(x => x.Comment).MaximumLength(2000);
    }
}
