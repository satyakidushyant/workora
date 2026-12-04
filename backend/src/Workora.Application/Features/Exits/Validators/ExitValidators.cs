using FluentValidation;
using Workora.Application.Features.Exits.Commands;
using Workora.Shared.Constants.Domain;
using Workora.Shared.Constants.Messages;

namespace Workora.Application.Features.Exits.Validators;

/// <summary>Validates <see cref="ResignCommand"/>.</summary>
public class ResignCommandValidator : AbstractValidator<ResignCommand>
{
    /// <summary>Initializes the rules.</summary>
    public ResignCommandValidator()
    {
        RuleFor(x => x.LastWorkingDay).NotEqual(default(DateOnly)).WithMessage(ExitMessages.ChooseDate);
        RuleFor(x => x.Reason).NotEmpty().WithMessage(ExitMessages.EnterReason)
            .MaximumLength(ExitLimits.ReasonMaxLength).WithMessage(string.Format(ExitMessages.TooLongFormat, ExitLimits.ReasonMaxLength));
    }
}

/// <summary>Validates <see cref="StartExitCommand"/>.</summary>
public class StartExitCommandValidator : AbstractValidator<StartExitCommand>
{
    /// <summary>Initializes the rules.</summary>
    public StartExitCommandValidator()
    {
        RuleFor(x => x.EmployeeId).GreaterThan(0).WithMessage(ExitMessages.ChooseEmployee);
        RuleFor(x => x.Type).IsInEnum().WithMessage(ExitMessages.ChooseType);
        RuleFor(x => x.LastWorkingDay).NotEqual(default(DateOnly)).WithMessage(ExitMessages.ChooseDate);
        RuleFor(x => x.Reason).NotEmpty().WithMessage(ExitMessages.EnterReason)
            .MaximumLength(ExitLimits.ReasonMaxLength).WithMessage(string.Format(ExitMessages.TooLongFormat, ExitLimits.ReasonMaxLength));
    }
}

/// <summary>Validates <see cref="AcceptExitCommand"/>.</summary>
public class AcceptExitCommandValidator : AbstractValidator<AcceptExitCommand>
{
    /// <summary>Initializes the rules.</summary>
    public AcceptExitCommandValidator()
    {
        RuleFor(x => x.LastWorkingDay).NotEqual(default(DateOnly)).WithMessage(ExitMessages.ChooseDate);
        RuleFor(x => x.Note).MaximumLength(ExitLimits.ReasonMaxLength).WithMessage(string.Format(ExitMessages.TooLongFormat, ExitLimits.ReasonMaxLength));
    }
}

/// <summary>Validates <see cref="WithdrawExitCommand"/>.</summary>
public class WithdrawExitCommandValidator : AbstractValidator<WithdrawExitCommand>
{
    /// <summary>Initializes the rules.</summary>
    public WithdrawExitCommandValidator() =>
        RuleFor(x => x.Note).NotEmpty().WithMessage(ExitMessages.EnterNote)
            .MaximumLength(ExitLimits.ReasonMaxLength).WithMessage(string.Format(ExitMessages.TooLongFormat, ExitLimits.ReasonMaxLength));
}

/// <summary>Validates <see cref="MarkExitItemCommand"/>.</summary>
public class MarkExitItemCommandValidator : AbstractValidator<MarkExitItemCommand>
{
    /// <summary>Initializes the rules.</summary>
    public MarkExitItemCommandValidator() =>
        RuleFor(x => x.Note).MaximumLength(ExitLimits.ItemNoteMaxLength).WithMessage(string.Format(ExitMessages.TooLongFormat, ExitLimits.ItemNoteMaxLength));
}
