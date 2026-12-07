using FluentValidation;
using Workora.Application.Features.Shifts.Commands;
using Workora.Application.Features.Shifts.Common;
using Workora.Shared.Constants.Messages;

namespace Workora.Application.Features.Shifts.Validators;

/// <summary>
/// Validator for <see cref="UpdateShiftCommand"/>.
/// </summary>
public class UpdateShiftCommandValidator : AbstractValidator<UpdateShiftCommand>
{
    /// <summary>
    /// Initializes validation rules for updating a shift.
    /// </summary>
    public UpdateShiftCommandValidator()
    {
        RuleFor(x => x.Id).GreaterThan(0).WithMessage(ShiftMessages.ValidShiftIDIsRequired);
        RuleFor(x => x.Name).NotEmpty().MaximumLength(100).WithMessage(ShiftMessages.ShiftNameIsRequired);
        RuleFor(x => x.Code).NotEmpty().MaximumLength(50).WithMessage(ShiftMessages.ShiftCodeIsRequired);
        RuleFor(x => x.Description).MaximumLength(500);
        ShiftRules.AddTimingRules(this, x => x.StartTime, x => x.EndTime, x => x.SpansMidnight, x => x.GracePeriodMinutes, x => x.BreakMinutes);
        ShiftRules.AddDayThresholdRules(this, x => x.StartTime, x => x.EndTime, x => x.SpansMidnight, x => x.HalfDayHours, x => x.FullDayHours);
    }
}
