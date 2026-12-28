using FluentValidation;
using Workora.Application.Features.Employees.Commands;
using Workora.Shared.Constants.Messages;

namespace Workora.Application.Features.Employees.Validators;

/// <summary>
/// Validator for <see cref="UpsertBankDetailsCommand"/>.
/// </summary>
public class UpsertBankDetailsCommandValidator : AbstractValidator<UpsertBankDetailsCommand>
{
    /// <summary>
    /// Initializes validation rules for bank details.
    /// </summary>
    public UpsertBankDetailsCommandValidator()
    {
        RuleFor(x => x.EmployeeId).NotEmpty().WithMessage(EmployeeMessages.ValidEmployeeIDIsRequired);
        RuleFor(x => x.BankName).NotEmpty().MaximumLength(150).WithMessage(EmployeeMessages.BankNameIsRequired);
        RuleFor(x => x.AccountNumber).NotEmpty().MaximumLength(100).WithMessage(EmployeeMessages.AccountNumberIsRequired);
        RuleFor(x => x.AccountHolderName).NotEmpty().MaximumLength(150).WithMessage(EmployeeMessages.AccountHolderNameIsRequired);
        RuleFor(x => x.BranchCode).MaximumLength(50);
        RuleFor(x => x.SwiftCode).MaximumLength(50);
        RuleFor(x => x.CurrentPassword).NotEmpty().WithMessage(EmployeeMessages.EnterPasswordForBankDetails);
    }
}
