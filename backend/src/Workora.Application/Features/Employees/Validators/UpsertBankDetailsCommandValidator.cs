using FluentValidation;
using MediatR;
using Workora.Application.Features.Employees.Commands;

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
        RuleFor(x => x.EmployeeId).GreaterThan(0).WithMessage("Valid employee ID is required.");
        RuleFor(x => x.BankName).NotEmpty().MaximumLength(150).WithMessage("Bank name is required.");
        RuleFor(x => x.AccountNumber).NotEmpty().MaximumLength(100).WithMessage("Account number is required.");
        RuleFor(x => x.AccountHolderName).NotEmpty().MaximumLength(150).WithMessage("Account holder name is required.");
    }
}
