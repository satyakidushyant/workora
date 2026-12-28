using FluentValidation;
using Workora.Application.Features.Employees.Commands;
using Workora.Shared.Constants.Messages;

namespace Workora.Application.Features.Employees.Validators;

/// <summary>
/// Validator for <see cref="TerminateEmployeeCommand"/>.
/// </summary>
public class TerminateEmployeeCommandValidator : AbstractValidator<TerminateEmployeeCommand>
{
    /// <summary>
    /// Initializes validation rules for terminating an employee.
    /// </summary>
    public TerminateEmployeeCommandValidator()
    {
        RuleFor(x => x.Id).NotEmpty().WithMessage(EmployeeMessages.ValidEmployeeIDIsRequired);
    }
}
