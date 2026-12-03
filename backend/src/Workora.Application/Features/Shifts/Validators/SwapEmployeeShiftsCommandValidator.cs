using FluentValidation;
using Workora.Application.Features.Shifts.Commands;
using Workora.Shared.Constants.Messages;

namespace Workora.Application.Features.Shifts.Validators;

/// <summary>
/// Validator for <see cref="SwapEmployeeShiftsCommand"/>.
/// </summary>
public class SwapEmployeeShiftsCommandValidator : AbstractValidator<SwapEmployeeShiftsCommand>
{
    /// <summary>
    /// Initializes validation rules for SwapEmployeeShiftsCommand.
    /// </summary>
    public SwapEmployeeShiftsCommandValidator()
    {
        RuleFor(x => x.EmployeeId1).GreaterThan(0).WithMessage(ShiftMessages.ValidEmployee1IDIsRequired);
        RuleFor(x => x.EmployeeId2).GreaterThan(0).WithMessage(ShiftMessages.ValidEmployee2IDIsRequired);
        RuleFor(x => x.EmployeeId2).NotEqual(x => x.EmployeeId1).WithMessage(ShiftMessages.ChooseTwoDifferentEmployees);
    }
}
