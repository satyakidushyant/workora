using FluentValidation;
using Workora.Application.Features.Payroll.Common;

namespace Workora.Application.Features.Payroll.Commands.CreateSalaryStructure;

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
        RuleFor(x => x.CompanyId).GreaterThan(0).WithMessage("Valid company ID is required.");
        RuleFor(x => x.Name).NotEmpty().WithMessage("Enter a name.").MaximumLength(150);
        RuleFor(x => x.Description).MaximumLength(500);
        RuleFor(x => x.Components).NotNull().WithMessage("Components are required.");
        RuleFor(x => x.Components).Must(SalaryComponentRules.HaveUniqueCodes).WithMessage("Two components use the same code.");
        RuleForEach(x => x.Components).SetValidator(new SalaryComponentRules());
    }
}
