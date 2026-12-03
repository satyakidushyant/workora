using FluentValidation;
using Workora.Application.Features.Payroll.Commands;
using Workora.Shared.Constants.Messages;

namespace Workora.Application.Features.Payroll.Validators;

/// <summary>
/// Validator for <see cref="UpdatePayheadCommand"/>.
/// </summary>
public class UpdatePayheadCommandValidator : AbstractValidator<UpdatePayheadCommand>
{
    /// <summary>
    /// Initializes validation rules for UpdatePayheadCommand.
    /// </summary>
    public UpdatePayheadCommandValidator()
    {
        RuleFor(x => x.Id).GreaterThan(0).WithMessage(PayrollMessages.ValidPayheadIDIsRequired);
        RuleFor(x => x.Name).NotEmpty().WithMessage(PayrollMessages.PayheadNameIsRequired);
        RuleFor(x => x.Code).NotEmpty().WithMessage(PayrollMessages.PayheadCodeIsRequired);
    }
}
