using FluentValidation;
using Workora.Application.Features.Leave.Commands;
using Workora.Shared.Constants.Messages;

namespace Workora.Application.Features.Leave.Validators;

/// <summary>
/// Validator for <see cref="SetLeaveAllocationCommand"/>.
/// </summary>
public class SetLeaveAllocationCommandValidator : AbstractValidator<SetLeaveAllocationCommand>
{
    /// <summary>
    /// Initializes a new instance of the <see cref="SetLeaveAllocationCommandValidator"/> class.
    /// </summary>
    public SetLeaveAllocationCommandValidator()
    {
        RuleFor(x => x.EmployeeId).GreaterThan(0);
        RuleFor(x => x.LeaveTypeId).GreaterThan(0);
        RuleFor(x => x.Year).InclusiveBetween(2000, 2100).WithMessage(LeaveMessages.EnterValidYear);
        RuleFor(x => x.AllocatedDays).GreaterThanOrEqualTo(0).WithMessage(LeaveMessages.AllocatedDaysCannotBeNegative)
            .LessThanOrEqualTo(366).WithMessage(LeaveMessages.AllocatedDaysCannotBeMoreThan)
            .Must(d => d * 2 == Math.Floor(d * 2)).WithMessage(LeaveMessages.UseWholeOrHalfDays);
    }
}
