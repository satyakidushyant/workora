using FluentValidation;
using Workora.Application.Features.Payroll.Commands;
using Workora.Shared.Constants.Messages;

namespace Workora.Application.Features.Payroll.Validators;

/// <summary>
/// Validator for <see cref="ProcessPayrollRunCommand"/>.
/// </summary>
public class ProcessPayrollRunCommandValidator : AbstractValidator<ProcessPayrollRunCommand>
{
    /// <summary>
    /// Initializes validation rules for ProcessPayrollRunCommand.
    /// </summary>
    public ProcessPayrollRunCommandValidator()
    {
        RuleFor(x => x.PayrollRunId).NotEmpty().WithMessage(PayrollMessages.ValidPayrollRunIDIsRequired);
    }
}
