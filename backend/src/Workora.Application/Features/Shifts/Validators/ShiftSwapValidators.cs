using FluentValidation;
using Workora.Application.Features.Shifts.Commands;
using Workora.Shared.Constants.Domain;
using Workora.Shared.Constants.Messages;

namespace Workora.Application.Features.Shifts.Validators;

/// <summary>Validates <see cref="RequestShiftSwapCommand"/>.</summary>
public class RequestShiftSwapCommandValidator : AbstractValidator<RequestShiftSwapCommand>
{
    /// <summary>Initializes the rules.</summary>
    public RequestShiftSwapCommandValidator()
    {
        RuleFor(x => x.ColleagueId).GreaterThan(0).WithMessage(ShiftSwapMessages.ChooseColleague);
        RuleFor(x => x.SwapDate).NotEqual(default(DateOnly)).WithMessage(ShiftSwapMessages.ChooseDate);
        RuleFor(x => x.Reason).NotEmpty().WithMessage(ShiftSwapMessages.EnterReason)
            .MaximumLength(ShiftSwapLimits.ReasonMaxLength)
            .WithMessage(string.Format(ShiftSwapMessages.ReasonTooLongFormat, ShiftSwapLimits.ReasonMaxLength));
    }
}

/// <summary>Validates <see cref="AnswerShiftSwapCommand"/>.</summary>
public class AnswerShiftSwapCommandValidator : AbstractValidator<AnswerShiftSwapCommand>
{
    /// <summary>Initializes the rules.</summary>
    public AnswerShiftSwapCommandValidator() =>
        RuleFor(x => x.Note).MaximumLength(ShiftSwapLimits.NoteMaxLength)
            .WithMessage(string.Format(ShiftSwapMessages.NoteTooLongFormat, ShiftSwapLimits.NoteMaxLength));
}

/// <summary>Validates <see cref="ApproveShiftSwapCommand"/>.</summary>
public class ApproveShiftSwapCommandValidator : AbstractValidator<ApproveShiftSwapCommand>
{
    /// <summary>Initializes the rules.</summary>
    public ApproveShiftSwapCommandValidator() =>
        RuleFor(x => x.Note).MaximumLength(ShiftSwapLimits.NoteMaxLength)
            .WithMessage(string.Format(ShiftSwapMessages.NoteTooLongFormat, ShiftSwapLimits.NoteMaxLength));
}

/// <summary>Validates <see cref="RejectShiftSwapCommand"/>.</summary>
public class RejectShiftSwapCommandValidator : AbstractValidator<RejectShiftSwapCommand>
{
    /// <summary>Initializes the rules.</summary>
    public RejectShiftSwapCommandValidator() =>
        RuleFor(x => x.Note).MaximumLength(ShiftSwapLimits.NoteMaxLength)
            .WithMessage(string.Format(ShiftSwapMessages.NoteTooLongFormat, ShiftSwapLimits.NoteMaxLength));
}
