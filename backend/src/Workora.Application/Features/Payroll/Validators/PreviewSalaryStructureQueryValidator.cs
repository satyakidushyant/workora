using FluentValidation;
using Workora.Application.Features.Payroll.Queries;
using Workora.Shared.Constants.Domain;
using Workora.Shared.Constants.Messages;

namespace Workora.Application.Features.Payroll.Validators;

/// <summary>Validates a structure preview like the structure itself.</summary>
public class PreviewSalaryStructureQueryValidator : AbstractValidator<PreviewSalaryStructureQuery>
{
    /// <summary>Creates the validator.</summary>
    public PreviewSalaryStructureQueryValidator()
    {
        RuleFor(x => x.MonthlyBasic).GreaterThan(0).WithMessage(PayFormulaMessages.EnterBasic)
            .LessThan(PayFormulaLimits.MaxPreviewBasic).WithMessage(PayFormulaMessages.EnterBasic);
        RuleFor(x => x.Components).NotNull().WithMessage(PayrollMessages.ComponentsAreRequired);
        RuleForEach(x => x.Components).SetValidator(new SalaryComponentRules());
        RuleFor(x => x.Components).Custom((components, context) =>
            SalaryComponentRules.AddFormulaProblems(components, (i, message) => context.AddFailure($"Components[{i}].Formula", message)));
    }
}
