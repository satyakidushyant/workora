using FluentValidation;
using Workora.Application.Features.Payroll.Commands;
using Workora.Shared.Constants.Messages;

namespace Workora.Application.Features.Payroll.Validators;

/// <summary>
/// Validates <see cref="CreateOffCycleRunCommand"/>.
/// </summary>
public sealed class CreateOffCycleRunCommandValidator : AbstractValidator<CreateOffCycleRunCommand>
{
    /// <summary>
    /// Initializes validation rules.
    /// </summary>
    public CreateOffCycleRunCommandValidator()
    {
        RuleFor(x => x.PeriodMonth).InclusiveBetween(1, 12).WithMessage(PayrollMessages.MonthMustBeBetween1And);
        RuleFor(x => x.PeriodYear).InclusiveBetween(2000, 2100).WithMessage(PayrollMessages.ValidYearIsRequired);
        RuleFor(x => x.Reason).Must(r => !string.IsNullOrWhiteSpace(r)).WithMessage(PayrollMessages.EnterTheReason).MaximumLength(500);
        RuleFor(x => x.Lines).NotEmpty().WithMessage(PayrollMessages.AddAtLeastOneAdjustment)
            .Must(l => l == null || l.Count <= 500).WithMessage(PayrollMessages.TooManyAdjustments);
        RuleForEach(x => x.Lines).ChildRules(line =>
        {
            line.RuleFor(l => l.EmployeeId).GreaterThan(0).WithMessage(PayrollMessages.ChooseTheEmployee);
            line.RuleFor(l => l.Name).Must(n => !string.IsNullOrWhiteSpace(n)).WithMessage(PayrollMessages.EnterWhatTheAdjustmentIs).MaximumLength(100);
            line.RuleFor(l => l.Type).IsInEnum().WithMessage(PayrollMessages.ChooseEarningOrDeduction);
            line.RuleFor(l => l.Amount).GreaterThan(0).WithMessage(PayrollMessages.AmountMustBeMoreThanZero)
                .LessThanOrEqualTo(100_000_000).WithMessage(PayrollMessages.AmountIsTooLarge);
        });
    }
}
