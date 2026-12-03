using FluentValidation;
using Workora.Application.Features.Payroll.Commands;
using Workora.Shared.Constants.Messages;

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
        RuleFor(x => x.EmployeeId).GreaterThan(0).WithMessage(PayrollMessages.ValidEmployeeIDIsRequired);
        RuleFor(x => x.SalaryStructureId).GreaterThan(0).WithMessage(PayrollMessages.ChooseSalaryStructure);
        RuleFor(x => x.BaseSalary).GreaterThan(0).WithMessage(PayrollMessages.EnterMonthlyBasicSalaryAboveZero)
            .LessThan(100_000_000m).WithMessage(PayrollMessages.EnterSmallerAmount);
        RuleFor(x => x.EffectiveTo)
            .Must((x, to) => !to.HasValue || to.Value >= x.EffectiveFrom)
            .WithMessage(PayrollMessages.EndDateMustBeOnOr);
    }
}
