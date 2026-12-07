using FluentValidation;
using Workora.Application.Features.Payroll.Common;
using Workora.Application.Features.Payroll.DTOs;
using Workora.Domain.Enums;
using Workora.Shared.Constants.Messages;

namespace Workora.Application.Features.Payroll.Validators;

/// <summary>
/// Rules for one component of a salary structure, shared by create and update.
/// </summary>
public sealed class SalaryComponentRules : AbstractValidator<CreateSalaryComponentDto>
{
    /// <summary>
    /// Initializes a new instance of the <see cref="SalaryComponentRules"/> class.
    /// </summary>
    public SalaryComponentRules()
    {
        RuleFor(x => x.Name).NotEmpty().WithMessage(PayrollMessages.EnterName).MaximumLength(100);
        RuleFor(x => x.Code)
            .NotEmpty().WithMessage(PayrollMessages.EnterCode)
            .MaximumLength(20)
            .Matches("^[A-Za-z0-9_]+$").WithMessage(PayrollMessages.UseLettersNumbersAndUnderscoresOnly)
            .Must(c => !string.Equals(c?.Trim(), PayrollCalculator.BasicCode, StringComparison.OrdinalIgnoreCase))
            .WithMessage(PayrollMessages.BasicIsUsedForBasicSalary);
        RuleFor(x => x.Type).IsInEnum().WithMessage(PayrollMessages.ChooseEarningOrDeduction);
        RuleFor(x => x.CalculationType).IsInEnum().WithMessage(PayrollMessages.ChooseHowItIsWorkedOut);
        RuleFor(x => x.DefaultValue).GreaterThanOrEqualTo(0).WithMessage(PayrollMessages.EnterZeroOrMore);
        RuleFor(x => x.DefaultValue).LessThanOrEqualTo(100)
            .When(x => x.CalculationType is CalculationType.PercentageOfBasic or CalculationType.PercentageOfGross)
            .WithMessage(PayrollMessages.PercentageCannotBeMoreThan100);
    }

    /// <summary>
    /// True when no two components share a code.
    /// </summary>
    /// <summary>Reports each formula line's problem by index.</summary>
    public static void AddFormulaProblems(IReadOnlyList<CreateSalaryComponentDto>? components, Action<int, string> add)
    {
        if (components == null) return;
        foreach (var (index, message) in PayFormula.StructureProblems(
                     components.Select(c => new PayFormula.Line(c.Code, c.Type, c.CalculationType, c.Formula)).ToList()))
            add(index, message);
    }

    public static bool HaveUniqueCodes(IReadOnlyList<CreateSalaryComponentDto>? components) =>
        components == null ||
        components.Select(c => (c.Code ?? string.Empty).Trim().ToUpperInvariant()).Distinct().Count() == components.Count;
}
