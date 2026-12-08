using FluentValidation;
using Workora.Application.Features.Payroll.Commands;
using Workora.Shared.Constants.Domain;
using Workora.Shared.Constants.Messages;

namespace Workora.Application.Features.Payroll.Validators;

/// <summary>Checks <see cref="SavePayrollApprovalLevelsCommand"/>.</summary>
public sealed class SavePayrollApprovalLevelsCommandValidator : AbstractValidator<SavePayrollApprovalLevelsCommand>
{
    /// <summary>Initializes a new instance of the <see cref="SavePayrollApprovalLevelsCommandValidator"/> class.</summary>
    public SavePayrollApprovalLevelsCommandValidator()
    {
        RuleFor(x => x.Levels).NotNull().Must(l => l.Count <= PayrollApprovalLimits.MaxLevels).WithMessage(PayrollApprovalMessages.TooManyLevels);
        RuleForEach(x => x.Levels).ChildRules(level =>
        {
            level.RuleFor(l => l.Name).Must(n => !string.IsNullOrWhiteSpace(n)).WithMessage(PayrollApprovalMessages.NameRequired)
                .Must(n => (n ?? "").Trim().Length <= PayrollApprovalLimits.NameMaxLength).WithMessage(PayrollApprovalMessages.NameTooLong);
            level.RuleFor(l => l.RoleId).GreaterThan(0).WithMessage(PayrollApprovalMessages.RoleNotApprover);
        });
        RuleFor(x => x.Levels)
            .Must(l => l == null || l.Select(x => (x.Name ?? "").Trim().ToUpperInvariant()).Distinct().Count() == l.Count)
            .WithMessage(PayrollApprovalMessages.NamesRepeated);
    }
}
