using FluentValidation;
using MediatR;
using Workora.Application.Features.Employees.Commands;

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
            .NotEmpty().WithMessage("Employee bulk import list cannot be empty.");
    }
}
