using FluentValidation;
using Workora.Application.Features.Shifts.Commands;
using Workora.Shared.Constants.Messages;

namespace Workora.Application.Features.Shifts.Validators;

/// <summary>
/// Validator for <see cref="AssignShiftCommand"/>.
/// </summary>
public class AssignShiftCommandValidator : AbstractValidator<AssignShiftCommand>
{
    /// <summary>
    /// Initializes validation rules for shift assignment.
    /// </summary>
    public AssignShiftCommandValidator()
    {
        RuleFor(x => x.EmployeeId).GreaterThan(0).WithMessage(ShiftMessages.ValidEmployeeIDIsRequired);
        RuleFor(x => x.ShiftId).GreaterThan(0).WithMessage(ShiftMessages.ValidShiftIDIsRequired);
        RuleFor(x => x.EffectiveTo)
            .Must((x, to) => !to.HasValue || to.Value >= x.EffectiveFrom)
            .WithMessage(ShiftMessages.EndDateCannotBeBeforeStart);
    }
}
