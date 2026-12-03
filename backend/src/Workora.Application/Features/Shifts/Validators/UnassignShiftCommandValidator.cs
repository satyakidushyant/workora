using FluentValidation;
using MediatR;
using Workora.Application.Features.Shifts.Commands;

namespace Workora.Application.Features.Shifts.Validators;

/// <summary>
/// Validator for <see cref="UnassignShiftCommand"/>.
/// </summary>
public class UnassignShiftCommandValidator : AbstractValidator<UnassignShiftCommand>
{
    /// <summary>
    /// Initializes validation rules for unassigning a shift.
    /// </summary>
    public UnassignShiftCommandValidator()
    {
        RuleFor(x => x.EmployeeId).GreaterThan(0).WithMessage("Valid employee ID is required.");
    }
}
