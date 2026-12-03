using FluentValidation;
using Workora.Application.Features.Payroll.Commands;
using Workora.Shared.Constants.Messages;

namespace Workora.Application.Features.Payroll.Validators;

/// <summary>
/// Validator for <see cref="DisbursePayrollRunCommand"/>.
/// </summary>
public class DisbursePayrollRunCommandValidator : AbstractValidator<DisbursePayrollRunCommand>
{
    /// <summary>
    /// Initializes validation rules for <see cref="DisbursePayrollRunCommand"/>.
    /// </summary>
    public DisbursePayrollRunCommandValidator()
    {
        RuleFor(x => x.Id).GreaterThan(0).WithMessage(PayrollMessages.ValidIdIsRequired);
    }
}
