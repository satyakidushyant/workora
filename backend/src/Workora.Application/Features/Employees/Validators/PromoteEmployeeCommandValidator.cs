using FluentValidation;
using Workora.Application.Common.Identifiers;
using Workora.Application.Common.Interfaces;
using Workora.Application.Features.Employees.Commands;
using Workora.Domain.Entities;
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
    /// <param name="ids">Looks the designation uuid up.</param>
    public PromoteEmployeeCommandValidator(IEntityIdResolver ids)
    {
        RuleFor(x => x.Id).GreaterThan(0).WithMessage(EmployeeMessages.ValidEmployeeIDIsRequired);
        RuleFor(x => x.NewDesignationId).Cascade(CascadeMode.Stop)
            .NotEmpty().WithMessage(EmployeeMessages.ValidNewDesignationIDIsRequired)
            .MustAsync(ids.ExistsAsync<Designation>).WithMessage(ReferenceMessages.DesignationNotFound);
        RuleFor(x => x.NewBasicSalary)
            .GreaterThan(0).When(x => x.NewBasicSalary.HasValue)
            .WithMessage(EmployeeMessages.SalaryMustBeGreaterThanZero);
        RuleFor(x => x.Remarks)
            .MaximumLength(500).WithMessage(EmployeeMessages.RemarksCannotExceed500Characters);
    }
}
