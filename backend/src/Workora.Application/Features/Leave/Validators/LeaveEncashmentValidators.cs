using FluentValidation;
using Workora.Application.Features.Leave.Commands;
using Workora.Shared.Constants.Domain;
using Workora.Shared.Constants.Messages;

namespace Workora.Application.Features.Leave.Validators;

/// <summary>Validates <see cref="AskLeaveEncashmentCommand"/>.</summary>
public class AskLeaveEncashmentCommandValidator : AbstractValidator<AskLeaveEncashmentCommand>
{
    /// <summary>Builds the rules.</summary>
    public AskLeaveEncashmentCommandValidator()
    {
        RuleFor(x => x.LeaveTypeId).GreaterThan(0).WithMessage(LeaveEncashmentMessages.ChooseLeaveType);
        RuleFor(x => x.Days).GreaterThan(0).WithMessage(LeaveEncashmentMessages.EnterDays)
            .LessThanOrEqualTo(LeaveEncashmentLimits.MaxDaysPerYear).WithMessage(LeaveEncashmentMessages.EnterDays)
            .Must(d => d * 2 == Math.Floor(d * 2)).WithMessage(LeaveEncashmentMessages.UseWholeOrHalfDays);
        RuleFor(x => x.Reason).MaximumLength(LeaveEncashmentLimits.ReasonMaxLength).WithMessage(LeaveEncashmentMessages.ReasonTooLong);
    }
}

/// <summary>Validates <see cref="ApproveLeaveEncashmentCommand"/>.</summary>
public class ApproveLeaveEncashmentCommandValidator : AbstractValidator<ApproveLeaveEncashmentCommand>
{
    /// <summary>Builds the rules.</summary>
    public ApproveLeaveEncashmentCommandValidator()
    {
        RuleFor(x => x.Id).GreaterThan(0);
        RuleFor(x => x.Note).MaximumLength(LeaveEncashmentLimits.NoteMaxLength).WithMessage(LeaveEncashmentMessages.NoteTooLong);
    }
}

/// <summary>Validates <see cref="RejectLeaveEncashmentCommand"/>.</summary>
public class RejectLeaveEncashmentCommandValidator : AbstractValidator<RejectLeaveEncashmentCommand>
{
    /// <summary>Builds the rules.</summary>
    public RejectLeaveEncashmentCommandValidator()
    {
        RuleFor(x => x.Id).GreaterThan(0);
        RuleFor(x => x.Note).MaximumLength(LeaveEncashmentLimits.NoteMaxLength).WithMessage(LeaveEncashmentMessages.NoteTooLong);
    }
}

/// <summary>Validates <see cref="CancelLeaveEncashmentCommand"/>.</summary>
public class CancelLeaveEncashmentCommandValidator : AbstractValidator<CancelLeaveEncashmentCommand>
{
    /// <summary>Builds the rules.</summary>
    public CancelLeaveEncashmentCommandValidator()
    {
        RuleFor(x => x.Id).GreaterThan(0);
    }
}
