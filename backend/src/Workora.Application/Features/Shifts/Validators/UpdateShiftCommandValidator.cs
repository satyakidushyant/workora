using AutoMapper;
using FluentValidation;
using MediatR;
using Workora.Application.Features.Shifts.Commands;
using Workora.Application.Features.Shifts.Common;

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
        RuleFor(x => x.Id).GreaterThan(0).WithMessage("Valid shift ID is required.");
        RuleFor(x => x.Name).NotEmpty().MaximumLength(100).WithMessage("Shift name is required.");
        RuleFor(x => x.Code).NotEmpty().MaximumLength(50).WithMessage("Shift code is required.");
        RuleFor(x => x.Description).MaximumLength(500);
        ShiftRules.AddTimingRules(this, x => x.StartTime, x => x.EndTime, x => x.SpansMidnight, x => x.GracePeriodMinutes, x => x.BreakMinutes);
    }
}
