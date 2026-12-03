using FluentValidation;
using Workora.Application.Features.Payroll.Commands;

namespace Workora.Application.Features.Payroll.Validators;

/// <summary>
/// Validator for <see cref="AssignSalaryStructureCommand"/>.
/// </summary>
public class AssignSalaryStructureCommandValidator : AbstractValidator<AssignSalaryStructureCommand>
{
    /// <summary>
    /// Initializes a new instance of the <see cref="AssignSalaryStructureCommandValidator"/> class.
    /// </summary>
    public AssignSalaryStructureCommandValidator()
    {
        RuleFor(x => x.EmployeeId).GreaterThan(0).WithMessage("Valid employee ID is required.");
        RuleFor(x => x.SalaryStructureId).GreaterThan(0).WithMessage("Choose a salary structure.");
        RuleFor(x => x.BaseSalary).GreaterThan(0).WithMessage("Enter a monthly basic salary above zero.")
            .LessThan(100_000_000m).WithMessage("Enter a smaller amount.");
        RuleFor(x => x.EffectiveTo)
            .Must((x, to) => !to.HasValue || to.Value >= x.EffectiveFrom)
            .WithMessage("The end date must be on or after the start date.");
    }
}
