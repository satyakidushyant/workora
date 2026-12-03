using FluentValidation;
using Workora.Application.Features.Employees.Commands;
using Workora.Shared.Constants.Messages;

namespace Workora.Application.Features.Employees.Validators;

/// <summary>
/// Validator for <see cref="TransferEmployeeCommand"/>.
/// </summary>
public class TransferEmployeeCommandValidator : AbstractValidator<TransferEmployeeCommand>
{
    /// <summary>
    /// Initializes validation rules for employee transfer.
    /// </summary>
    public TransferEmployeeCommandValidator()
    {
        RuleFor(x => x.Id).GreaterThan(0).WithMessage(EmployeeMessages.ValidEmployeeIDIsRequired);
        RuleFor(x => x.DepartmentId).GreaterThan(0).WithMessage(EmployeeMessages.ValidDepartmentIDIsRequired);
        RuleFor(x => x.DesignationId).GreaterThan(0).WithMessage(EmployeeMessages.ValidDesignationIDIsRequired);
        RuleFor(x => x.BranchId).GreaterThan(0).WithMessage(EmployeeMessages.ValidBranchIDIsRequired);
    }
}
