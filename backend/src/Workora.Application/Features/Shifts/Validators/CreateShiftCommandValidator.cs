using FluentValidation;
using Workora.Application.Common.Identifiers;
using Workora.Application.Common.Interfaces;
using Workora.Application.Features.Shifts.Commands;
using Workora.Application.Features.Shifts.Common;
using Workora.Domain.Entities;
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
    /// <param name="ids">Looks the company uuid up.</param>
    public CreateShiftCommandValidator(IEntityIdResolver ids)
    {
        RuleFor(x => x.CompanyId).Cascade(CascadeMode.Stop)
            .NotEmpty().WithMessage(ShiftMessages.ValidCompanyIDIsRequired)
            .MustAsync(ids.ExistsAsync<Company>).WithMessage(ReferenceMessages.CompanyNotFound);
        RuleFor(x => x.Name).NotEmpty().MaximumLength(100).WithMessage(ShiftMessages.ShiftNameIsRequired);
        RuleFor(x => x.Code).NotEmpty().MaximumLength(50).WithMessage(ShiftMessages.ShiftCodeIsRequired);
        RuleFor(x => x.Description).MaximumLength(500);
        ShiftRules.AddTimingRules(this, x => x.StartTime, x => x.EndTime, x => x.SpansMidnight, x => x.GracePeriodMinutes, x => x.BreakMinutes);
        ShiftRules.AddDayThresholdRules(this, x => x.StartTime, x => x.EndTime, x => x.SpansMidnight, x => x.HalfDayHours, x => x.FullDayHours);
    }
}
