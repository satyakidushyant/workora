using FluentValidation;
using Workora.Application.Features.CompanyMoves.Commands;
using Workora.Shared.Constants.Domain;
using Workora.Shared.Constants.Messages;

namespace Workora.Application.Features.CompanyMoves.Validators;

/// <summary>Validates <see cref="MoveEmployeeToCompanyCommand"/>.</summary>
public class MoveEmployeeToCompanyCommandValidator : AbstractValidator<MoveEmployeeToCompanyCommand>
{
    /// <summary>Initializes the rules.</summary>
    public MoveEmployeeToCompanyCommandValidator()
    {
        RuleFor(x => x.TargetCompanyId).GreaterThan(0).WithMessage(CompanyMoveMessages.ChooseCompany);
        RuleFor(x => x.MoveDate).NotEqual(default(DateOnly)).WithMessage(CompanyMoveMessages.ChooseDate);
        RuleFor(x => x.DepartmentId).GreaterThan(0).WithMessage(CompanyMoveMessages.ChooseDepartment);
        RuleFor(x => x.DesignationId).GreaterThan(0).WithMessage(CompanyMoveMessages.ChooseDesignation);
        RuleFor(x => x.BranchId).GreaterThan(0).WithMessage(CompanyMoveMessages.ChooseBranch);
        RuleFor(x => x.Reason).NotEmpty().WithMessage(CompanyMoveMessages.EnterReason)
            .MaximumLength(CompanyMoveLimits.ReasonMaxLength)
            .WithMessage(string.Format(CompanyMoveMessages.TooLongFormat, CompanyMoveLimits.ReasonMaxLength));
        RuleFor(x => x.BaseSalary).Must((x, b) => (b == null) == (x.SalaryStructureId == null)).WithMessage(CompanyMoveMessages.SalaryBoth);
        RuleFor(x => x.BaseSalary).GreaterThan(0).When(x => x.BaseSalary != null).WithMessage(CompanyMoveMessages.SalaryPositive);
    }
}
