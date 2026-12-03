using FluentValidation;
using Workora.Application.Features.Employees.Commands;
using Workora.Shared.Constants.Messages;

namespace Workora.Application.Features.Employees.Validators;

/// <summary>
/// Validator for <see cref="BulkImportEmployeesCommand"/>.
/// </summary>
public class BulkImportEmployeesCommandValidator : AbstractValidator<BulkImportEmployeesCommand>
{
    /// <summary>
    /// Initializes validation rules for BulkImportEmployeesCommand.
    /// </summary>
    public BulkImportEmployeesCommandValidator()
    {
        RuleFor(x => x.Employees)
            .NotEmpty().WithMessage(EmployeeMessages.EmployeeBulkImportListCannotBe);
    }
}
