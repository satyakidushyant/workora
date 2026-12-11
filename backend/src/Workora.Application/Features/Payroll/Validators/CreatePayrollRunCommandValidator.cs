using FluentValidation;
using Workora.Application.Features.Payroll.Commands;
using Workora.Shared.Constants.Messages;

namespace Workora.Application.Features.Payroll.Validators;

/// <summary>
/// Validator for <see cref="CreatePayrollRunCommand"/>. The month cannot be in the future.
/// </summary>
public class CreatePayrollRunCommandValidator : AbstractValidator<CreatePayrollRunCommand>
{
    /// <summary>
    /// Initializes a new instance of the <see cref="CreatePayrollRunCommandValidator"/> class.
    /// </summary>
    public CreatePayrollRunCommandValidator()
    {
        RuleFor(x => x.CompanyId).NotEmpty().WithMessage(PayrollMessages.ValidCompanyIDIsRequired);
        RuleFor(x => x.BranchId).NotEqual(Guid.Empty).When(x => x.BranchId.HasValue).WithMessage(PayrollMessages.ValidBranchIdIsRequired);
        RuleFor(x => x.PeriodMonth).InclusiveBetween(1, 12).WithMessage(PayrollMessages.MonthMustBeBetween1And);
        RuleFor(x => x.PeriodYear).InclusiveBetween(2000, 2100).WithMessage(PayrollMessages.ValidYearIsRequired);
        RuleFor(x => x)
            .Must(x => x.PeriodYear * 12 + x.PeriodMonth <= DateTime.UtcNow.Year * 12 + DateTime.UtcNow.Month)
            .When(x => x.PeriodMonth is >= 1 and <= 12)
            .WithName("PeriodMonth")
            .WithMessage(PayrollMessages.YouCannotRunPayrollForFuture);
    }
}
