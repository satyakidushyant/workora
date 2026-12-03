using AutoMapper;
using FluentValidation;
using MediatR;
using Workora.Application.Features.Leave.Commands;

namespace Workora.Application.Features.Leave.Validators;

/// <summary>
/// Validator for <see cref="CreateLeaveTypeCommand"/>.
/// </summary>
public class CreateLeaveTypeCommandValidator : AbstractValidator<CreateLeaveTypeCommand>
{
    /// <summary>
    /// Initializes validation rules for creating a leave type.
    /// </summary>
    public CreateLeaveTypeCommandValidator()
    {
        RuleFor(x => x.CompanyId).GreaterThan(0).WithMessage("Valid company ID is required.");
        RuleFor(x => x.Name).NotEmpty().MaximumLength(100).WithMessage("Leave type name is required.");
        RuleFor(x => x.Code).NotEmpty().MaximumLength(50).WithMessage("Leave type code is required.");
        RuleFor(x => x.AnnualQuota).GreaterThanOrEqualTo(0).WithMessage("Annual quota cannot be negative.")
            .LessThanOrEqualTo(366).WithMessage("Annual quota cannot be more than 366 days.");
    }
}
