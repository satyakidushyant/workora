using FluentValidation;
using Workora.Application.Common.Identifiers;
using Workora.Application.Common.Interfaces;
using Workora.Application.Features.Employees.Commands;
using Workora.Domain.Entities;
using Workora.Shared.Constants.Messages;

namespace Workora.Application.Features.Employees.Validators;

/// <summary>
/// Validator for <see cref="UpdateEmployeeCommand"/>.
/// </summary>
public class UpdateEmployeeCommandValidator : AbstractValidator<UpdateEmployeeCommand>
{
    /// <summary>
    /// Initializes validation rules for updating an employee.
    /// </summary>
    /// <param name="ids">Checks the manager exists.</param>
    public UpdateEmployeeCommandValidator(IEntityIdResolver ids)
    {
        RuleFor(x => x.Id).NotEmpty().WithMessage(EmployeeMessages.ValidEmployeeIDIsRequired);
        RuleFor(x => x.FirstName).NotEmpty().MaximumLength(100).WithMessage(EmployeeMessages.FirstNameIsRequired);
        RuleFor(x => x.LastName).NotEmpty().MaximumLength(100).WithMessage(EmployeeMessages.LastNameIsRequired);
        RuleFor(x => x.ManagerId).MustAsync(ids.ExistsAsync<Employee>).WithMessage(ReferenceMessages.EmployeeNotFound);
    }
}
