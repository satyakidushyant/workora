using FluentValidation;
using Workora.Application.Features.Loans.Commands;
using Workora.Shared.Constants.Domain;
using Workora.Shared.Constants.Messages;

namespace Workora.Application.Features.Loans.Validators;

/// <summary>Validates <see cref="SettleLoanCommand"/>.</summary>
public class SettleLoanCommandValidator : AbstractValidator<SettleLoanCommand>
{
    /// <summary>Initializes validation rules.</summary>
    public SettleLoanCommandValidator()
    {
        RuleFor(x => x.Id).GreaterThan(0);
        RuleFor(x => x.Kind).IsInEnum().WithMessage(LoanMessages.ChooseHowClosed);
        RuleFor(x => x.SettledOn).NotEmpty().WithMessage(LoanMessages.ChooseClosingDate);
        RuleFor(x => x.Note).NotEmpty().WithMessage(LoanMessages.SayHowSettled)
            .MaximumLength(LoanLimits.ClosureNoteMaxLength)
            .WithMessage(string.Format(LoanMessages.ClosureNoteTooLongFormat, LoanLimits.ClosureNoteMaxLength));
    }
}
