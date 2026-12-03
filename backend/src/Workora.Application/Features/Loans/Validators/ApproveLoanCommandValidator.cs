using FluentValidation;
using MediatR;
using Workora.Application.Features.Loans.Commands;

namespace Workora.Application.Features.Loans.Validators;

/// <summary>Validates <see cref="ApproveLoanCommand"/>.</summary>
public class ApproveLoanCommandValidator : AbstractValidator<ApproveLoanCommand>
{
    /// <summary>Initializes validation rules.</summary>
    public ApproveLoanCommandValidator()
    {
        RuleFor(x => x.Id).GreaterThan(0);
        RuleFor(x => x.DisbursementDate).NotEmpty().WithMessage("Choose when the money is paid out.");
    }
}
