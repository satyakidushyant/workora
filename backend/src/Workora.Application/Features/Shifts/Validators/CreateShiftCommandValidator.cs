using FluentValidation;
using Workora.Application.Features.Shifts.Commands;
using Workora.Application.Features.Shifts.Common;
using Workora.Shared.Constants.Messages;

namespace Workora.Application.Features.Shifts.Validators;

/// <summary>
/// Validator for <see cref="CreateShiftCommand"/>.
/// </summary>
public class CreateShiftCommandValidator : AbstractValidator<CreateShiftCommand>
{
    /// <summary>
    /// Initializes validation rules for creating a shift.
    /// </summary>
    public CreateShiftCommandValidator()
    {
        RuleFor(x => x.CompanyId).GreaterThan(0).WithMessage(ShiftMessages.ValidCompanyIDIsRequired);
        RuleFor(x => x.Name).NotEmpty().MaximumLength(100).WithMessage(ShiftMessages.ShiftNameIsRequired);
        RuleFor(x => x.Code).NotEmpty().MaximumLength(50).WithMessage(ShiftMessages.ShiftCodeIsRequired);
        RuleFor(x => x.Description).MaximumLength(500);
        ShiftRules.AddTimingRules(this, x => x.StartTime, x => x.EndTime, x => x.SpansMidnight, x => x.GracePeriodMinutes, x => x.BreakMinutes);
        ShiftRules.AddDayThresholdRules(this, x => x.StartTime, x => x.EndTime, x => x.SpansMidnight, x => x.HalfDayHours, x => x.FullDayHours);
    }
}
