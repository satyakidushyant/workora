using FluentValidation;
using Workora.Application.Features.ShiftRosters.Commands;
using Workora.Shared.Constants.Messages;

namespace Workora.Application.Features.ShiftRosters.Validators;

/// <summary>Validates <see cref="DeleteShiftRosterCommand"/>.</summary>
public class DeleteShiftRosterCommandValidator : AbstractValidator<DeleteShiftRosterCommand>
{
    /// <summary>Initializes a new instance of the <see cref="DeleteShiftRosterCommandValidator"/> class.</summary>
    public DeleteShiftRosterCommandValidator()
    {
        RuleFor(x => x.Uuid).NotEmpty().WithMessage(ShiftRosterMessages.NotFound);
    }
}
