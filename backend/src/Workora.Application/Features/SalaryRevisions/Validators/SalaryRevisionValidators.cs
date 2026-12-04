using FluentValidation;
using Workora.Application.Features.SalaryRevisions.Commands;
using Workora.Domain.Enums;
using Workora.Shared.Constants.Domain;
using Workora.Shared.Constants.Messages;

namespace Workora.Application.Features.SalaryRevisions.Validators;

/// <summary>Validates <see cref="ProposeSalaryRevisionCommand"/>.</summary>
public class ProposeSalaryRevisionCommandValidator : AbstractValidator<ProposeSalaryRevisionCommand>
{
    /// <summary>Initializes the rules.</summary>
    public ProposeSalaryRevisionCommandValidator()
    {
        RuleFor(x => x.EmployeeId).GreaterThan(0).WithMessage(SalaryRevisionMessages.ChooseEmployee);
        RuleFor(x => x.Kind).IsInEnum().WithMessage(SalaryRevisionMessages.ChooseKind);
        RuleFor(x => x.Value).NotEqual(0m).WithMessage(SalaryRevisionMessages.EnterChange);
        RuleFor(x => x.Value)
            .InclusiveBetween(SalaryRevisionLimits.MinPercent, SalaryRevisionLimits.MaxPercent)
            .When(x => x.Kind == SalaryRevisionKind.Percentage && x.Value != 0m)
            .WithMessage(string.Format(SalaryRevisionMessages.PercentRangeFormat, SalaryRevisionLimits.MinPercent.ToString("0"), SalaryRevisionLimits.MaxPercent.ToString("0")));
        RuleFor(x => x.EffectiveFrom).NotEqual(default(DateOnly)).WithMessage(SalaryRevisionMessages.ChooseDate);
        RuleFor(x => x.Reason).NotEmpty().WithMessage(SalaryRevisionMessages.EnterReason)
            .MaximumLength(SalaryRevisionLimits.ReasonMaxLength)
            .WithMessage(string.Format(SalaryRevisionMessages.ReasonTooLongFormat, SalaryRevisionLimits.ReasonMaxLength));
        RuleFor(x => x.NewStructureId).GreaterThan(0).When(x => x.NewStructureId.HasValue).WithMessage(SalaryRevisionMessages.StructureNotFound);
    }
}

/// <summary>Validates <see cref="ForwardSalaryRevisionCommand"/>.</summary>
public class ForwardSalaryRevisionCommandValidator : AbstractValidator<ForwardSalaryRevisionCommand>
{
    /// <summary>Initializes the rules.</summary>
    public ForwardSalaryRevisionCommandValidator() =>
        RuleFor(x => x.Note).MaximumLength(SalaryRevisionLimits.NoteMaxLength)
            .WithMessage(string.Format(SalaryRevisionMessages.ReasonTooLongFormat, SalaryRevisionLimits.NoteMaxLength));
}

/// <summary>Validates <see cref="ApproveSalaryRevisionCommand"/>.</summary>
public class ApproveSalaryRevisionCommandValidator : AbstractValidator<ApproveSalaryRevisionCommand>
{
    /// <summary>Initializes the rules.</summary>
    public ApproveSalaryRevisionCommandValidator() =>
        RuleFor(x => x.Note).MaximumLength(SalaryRevisionLimits.NoteMaxLength)
            .WithMessage(string.Format(SalaryRevisionMessages.ReasonTooLongFormat, SalaryRevisionLimits.NoteMaxLength));
}

/// <summary>Validates <see cref="RejectSalaryRevisionCommand"/>.</summary>
public class RejectSalaryRevisionCommandValidator : AbstractValidator<RejectSalaryRevisionCommand>
{
    /// <summary>Initializes the rules.</summary>
    public RejectSalaryRevisionCommandValidator() =>
        RuleFor(x => x.Reason).NotEmpty().WithMessage(SalaryRevisionMessages.EnterRejectionReason)
            .MaximumLength(SalaryRevisionLimits.NoteMaxLength)
            .WithMessage(string.Format(SalaryRevisionMessages.ReasonTooLongFormat, SalaryRevisionLimits.NoteMaxLength));
}
