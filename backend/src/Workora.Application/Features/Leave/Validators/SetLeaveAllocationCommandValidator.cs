using FluentValidation;
using Workora.Application.Features.Leave.Commands;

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
        RuleFor(x => x.Year).InclusiveBetween(2000, 2100).WithMessage("Enter a valid year.");
        RuleFor(x => x.AllocatedDays).GreaterThanOrEqualTo(0).WithMessage("Allocated days cannot be negative.")
            .LessThanOrEqualTo(366).WithMessage("Allocated days cannot be more than 366.")
            .Must(d => d * 2 == Math.Floor(d * 2)).WithMessage("Use whole or half days.");
    }
}
