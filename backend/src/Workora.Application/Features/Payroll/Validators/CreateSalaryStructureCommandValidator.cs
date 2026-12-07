using FluentValidation;
using Workora.Application.Features.Payroll.Commands;
using Workora.Shared.Constants.Messages;

namespace Workora.Application.Features.Payroll.Validators;

/// <summary>
/// Validator for <see cref="CreateSalaryStructureCommand"/>. A structure may have no components (basic only).
/// </summary>
public class CreateSalaryStructureCommandValidator : AbstractValidator<CreateSalaryStructureCommand>
{
    /// <summary>
    /// Initializes a new instance of the <see cref="CreateSalaryStructureCommandValidator"/> class.
    /// </summary>
    public CreateSalaryStructureCommandValidator()
    {
        RuleFor(x => x.CompanyId).GreaterThan(0).WithMessage(PayrollMessages.ValidCompanyIDIsRequired);
        RuleFor(x => x.Name).NotEmpty().WithMessage(PayrollMessages.EnterName).MaximumLength(150);
        RuleFor(x => x.Description).MaximumLength(500);
        RuleFor(x => x.Components).NotNull().WithMessage(PayrollMessages.ComponentsAreRequired);
        RuleFor(x => x.Components).Must(SalaryComponentRules.HaveUniqueCodes).WithMessage(PayrollMessages.TwoComponentsUseSameCode);
        RuleForEach(x => x.Components).SetValidator(new SalaryComponentRules());
        RuleFor(x => x.Components).Custom((components, context) =>
            SalaryComponentRules.AddFormulaProblems(components, (i, message) => context.AddFailure($"Components[{i}].Formula", message)));
    }
}
