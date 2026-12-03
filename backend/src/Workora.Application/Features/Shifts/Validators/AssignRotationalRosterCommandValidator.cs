using FluentValidation;
using Workora.Application.Features.Shifts.Commands;
using Workora.Shared.Constants.Messages;

namespace Workora.Application.Features.Shifts.Validators;

/// <summary>
/// Validator for <see cref="AssignRotationalRosterCommand"/>.
/// </summary>
public class AssignRotationalRosterCommandValidator : AbstractValidator<AssignRotationalRosterCommand>
{
    /// <summary>
    /// Initializes validation rules for AssignRotationalRosterCommand.
    /// </summary>
    public AssignRotationalRosterCommandValidator()
    {
        RuleFor(x => x.EmployeeIds).NotEmpty().WithMessage(ShiftMessages.AtLeastOneEmployeeIDIs);
        RuleFor(x => x.ShiftId).GreaterThan(0).WithMessage(ShiftMessages.ValidShiftIDIsRequired);
        RuleFor(x => x.EmployeeIds).Must(ids => ids == null || ids.Count <= 500).WithMessage(ShiftMessages.AssignAtMost500EmployeesAt);
        RuleFor(x => x.EffectiveTo)
            .Must((x, to) => !to.HasValue || to.Value >= x.EffectiveFrom)
            .WithMessage(ShiftMessages.EndDateCannotBeBeforeStart);
    }
}
