using FluentValidation;
using Workora.Application.Features.Payroll.Common;

namespace Workora.Application.Features.Payroll.Commands.UpdateSalaryStructure;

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
        RuleFor(x => x.Id).GreaterThan(0).WithMessage("Valid structure ID is required.");
        RuleFor(x => x.Name).NotEmpty().WithMessage("Enter a name.").MaximumLength(150);
        RuleFor(x => x.Description).MaximumLength(500);
        RuleFor(x => x.Components).NotNull().WithMessage("Components are required.");
        RuleFor(x => x.Components).Must(SalaryComponentRules.HaveUniqueCodes).WithMessage("Two components use the same code.");
        RuleForEach(x => x.Components).SetValidator(new SalaryComponentRules());
    }
}
