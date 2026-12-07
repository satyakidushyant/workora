using FluentValidation;
using Workora.Application.Features.Branches.Commands;
using Workora.Application.Features.Payroll.Common;
using Workora.Shared.Constants.Messages;

namespace Workora.Application.Features.Branches.Validators;

/// <summary>
/// Validator for <see cref="CreateBranchCommand"/>.
/// </summary>
public class CreateBranchCommandValidator : AbstractValidator<CreateBranchCommand>
{
    /// <summary>
    /// Initializes validation rules for <see cref="CreateBranchCommand"/>.
    /// </summary>
    public CreateBranchCommandValidator()
    {
        RuleFor(x => x.CompanyId).GreaterThan(0).WithMessage(BranchMessages.ValidCompanyIDIsRequired);
        RuleFor(x => x.Name).NotEmpty().MaximumLength(200).WithMessage(BranchMessages.BranchNameIsRequiredAndCannot);
        RuleFor(x => x.Code).NotEmpty().MaximumLength(50).WithMessage(BranchMessages.BranchCodeIsRequiredAndCannot);
        RuleFor(x => x.Location).NotEmpty().MaximumLength(200).WithMessage(BranchMessages.LocationIsRequired);
        RuleFor(x => x.State).Must(ProfessionalTax.IsKnownState).WithMessage(BranchMessages.UnknownState);
    }
}
