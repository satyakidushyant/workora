using FluentValidation;
using Workora.Application.Features.ShiftRosters.Commands;
using Workora.Shared.Constants.Domain;
using Workora.Shared.Constants.Messages;

namespace Workora.Application.Features.ShiftRosters.Validators;

/// <summary>Validates <see cref="AssignShiftRosterCommand"/>.</summary>
public class AssignShiftRosterCommandValidator : AbstractValidator<AssignShiftRosterCommand>
{
    /// <summary>Initializes a new instance of the <see cref="AssignShiftRosterCommandValidator"/> class.</summary>
    public AssignShiftRosterCommandValidator()
    {
        RuleFor(x => x.Uuid).NotEmpty().WithMessage(ShiftRosterMessages.NotFound);
        RuleFor(x => x.EmployeeIds).Cascade(CascadeMode.Stop)
            .NotEmpty().WithMessage(ShiftRosterMessages.ChooseEmployees)
            .Must(ids => ids.Count <= RosterLimits.MaxEmployeesPerAssign)
            .WithMessage(string.Format(ShiftRosterMessages.TooManyEmployeesFormat, RosterLimits.MaxEmployeesPerAssign))
            .Must(ids => ids.All(id => id != Guid.Empty)).WithMessage(ShiftRosterMessages.EmployeeNotFound);
        RuleFor(x => x.StartDate).NotEqual(default(DateOnly)).WithMessage(ShiftRosterMessages.StartDateRequired);
        RuleFor(x => x.StartDay).GreaterThanOrEqualTo(1)
            .WithMessage(string.Format(ShiftRosterMessages.StartDayOutOfRangeFormat, RosterLimits.MaxCycleDays));
    }
}
