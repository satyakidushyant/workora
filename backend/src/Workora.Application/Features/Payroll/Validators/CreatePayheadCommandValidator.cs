using FluentValidation;
using Workora.Application.Features.Payroll.Commands;
using Workora.Shared.Constants.Messages;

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
        RuleFor(x => x.Name).NotEmpty().WithMessage(PayrollMessages.PayheadNameIsRequired);
        RuleFor(x => x.Code).NotEmpty().WithMessage(PayrollMessages.PayheadCodeIsRequired);
    }
}
