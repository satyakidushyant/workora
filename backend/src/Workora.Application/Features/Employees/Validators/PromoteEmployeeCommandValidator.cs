using FluentValidation;
using Workora.Application.Features.Employees.Commands;
using Workora.Shared.Constants.Messages;

namespace Workora.Application.Features.Employees.Validators;

/// <summary>
/// Validator for <see cref="PromoteEmployeeCommand"/>.
/// </summary>
public class PromoteEmployeeCommandValidator : AbstractValidator<PromoteEmployeeCommand>
{
    /// <summary>
    /// Initializes validation rules for promoting an employee.
    /// </summary>
    public PromoteEmployeeCommandValidator()
    {
        RuleFor(x => x.Id).GreaterThan(0).WithMessage(EmployeeMessages.ValidEmployeeIDIsRequired);
        RuleFor(x => x.NewDesignationId).GreaterThan(0).WithMessage(EmployeeMessages.ValidNewDesignationIDIsRequired);
        RuleFor(x => x.NewBasicSalary)
            .GreaterThan(0).When(x => x.NewBasicSalary.HasValue)
            .WithMessage(EmployeeMessages.SalaryMustBeGreaterThanZero);
        RuleFor(x => x.Remarks)
            .MaximumLength(500).WithMessage(EmployeeMessages.RemarksCannotExceed500Characters);
    }
}
