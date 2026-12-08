using FluentValidation;
using Workora.Application.Features.Payroll.Commands;
using Workora.Shared.Constants.Domain;
using Workora.Shared.Constants.Messages;

namespace Workora.Application.Features.Payroll.Validators;

/// <summary>Checks <see cref="SendBackPayrollRunCommand"/>.</summary>
public sealed class SendBackPayrollRunCommandValidator : AbstractValidator<SendBackPayrollRunCommand>
{
    /// <summary>Initializes a new instance of the <see cref="SendBackPayrollRunCommandValidator"/> class.</summary>
    public SendBackPayrollRunCommandValidator()
    {
        RuleFor(x => x.Reason).Must(r => !string.IsNullOrWhiteSpace(r)).WithMessage(PayrollApprovalMessages.ReasonRequired)
            .Must(r => (r ?? "").Trim().Length <= PayrollApprovalLimits.ReasonMaxLength).WithMessage(PayrollApprovalMessages.ReasonTooLong);
    }
}
