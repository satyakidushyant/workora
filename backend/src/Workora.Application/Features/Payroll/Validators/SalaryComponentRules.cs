using FluentValidation;
using Workora.Application.Features.Payroll.Common;
using Workora.Application.Features.Payroll.DTOs;
using Workora.Domain.Enums;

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
        RuleFor(x => x.Name).NotEmpty().WithMessage("Enter a name.").MaximumLength(100);
        RuleFor(x => x.Code)
            .NotEmpty().WithMessage("Enter a code.")
            .MaximumLength(20)
            .Matches("^[A-Za-z0-9_]+$").WithMessage("Use letters, numbers and underscores only.")
            .Must(c => !string.Equals(c?.Trim(), PayrollCalculator.BasicCode, StringComparison.OrdinalIgnoreCase))
            .WithMessage("BASIC is used for the basic salary. Choose another code.");
        RuleFor(x => x.Type).IsInEnum().WithMessage("Choose earning or deduction.");
        RuleFor(x => x.CalculationType).IsInEnum().WithMessage("Choose how it is worked out.");
        RuleFor(x => x.DefaultValue).GreaterThanOrEqualTo(0).WithMessage("Enter zero or more.");
        RuleFor(x => x.DefaultValue).LessThanOrEqualTo(100)
            .When(x => x.CalculationType != CalculationType.Fixed)
            .WithMessage("A percentage cannot be more than 100.");
    }

    /// <summary>
    /// True when no two components share a code.
    /// </summary>
    public static bool HaveUniqueCodes(IReadOnlyList<CreateSalaryComponentDto>? components) =>
        components == null ||
        components.Select(c => (c.Code ?? string.Empty).Trim().ToUpperInvariant()).Distinct().Count() == components.Count;
}
