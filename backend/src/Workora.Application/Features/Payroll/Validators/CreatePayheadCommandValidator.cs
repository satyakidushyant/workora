using FluentValidation;
using Workora.Application.Features.Payroll.Commands;

namespace Workora.Application.Features.Payroll.Validators;

/// <summary>
/// Validator for <see cref="CreatePayheadCommand"/>.
/// </summary>
public class CreatePayheadCommandValidator : AbstractValidator<CreatePayheadCommand>
{
    /// <summary>
    /// Initializes validation rules for CreatePayheadCommand.
    /// </summary>
    public CreatePayheadCommandValidator()
    {
        RuleFor(x => x.Name).NotEmpty().WithMessage("Payhead name is required.");
        RuleFor(x => x.Code).NotEmpty().WithMessage("Payhead code is required.");
    }
}
