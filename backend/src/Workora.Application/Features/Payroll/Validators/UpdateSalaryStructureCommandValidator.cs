using FluentValidation;
using Workora.Application.Features.Payroll.Commands;
using Workora.Shared.Constants.Messages;

namespace Workora.Application.Features.Payroll.Validators;

/// <summary>
/// Validator for <see cref="UpdateSalaryStructureCommand"/>.
/// </summary>
public class UpdateSalaryStructureCommandValidator : AbstractValidator<UpdateSalaryStructureCommand>
{
    /// <summary>
    /// Initializes a new instance of the <see cref="UpdateSalaryStructureCommandValidator"/> class.
    /// </summary>
    public UpdateSalaryStructureCommandValidator()
    {
        RuleFor(x => x.Id).GreaterThan(0).WithMessage(PayrollMessages.ValidStructureIDIsRequired);
        RuleFor(x => x.Name).NotEmpty().WithMessage(PayrollMessages.EnterName).MaximumLength(150);
        RuleFor(x => x.Description).MaximumLength(500);
        RuleFor(x => x.Components).NotNull().WithMessage(PayrollMessages.ComponentsAreRequired);
        RuleFor(x => x.Components).Must(SalaryComponentRules.HaveUniqueCodes).WithMessage(PayrollMessages.TwoComponentsUseSameCode);
        RuleForEach(x => x.Components).SetValidator(new SalaryComponentRules());
        RuleFor(x => x.Components).Custom((components, context) =>
            SalaryComponentRules.AddFormulaProblems(components, (i, message) => context.AddFailure($"Components[{i}].Formula", message)));
    }
}
