using FluentValidation;
using MediatR;
using Workora.Application.Features.SuperAdmin.Commands;

namespace Workora.Application.Features.SuperAdmin.Validators;

/// <summary>
/// Validator for <see cref="SuspendOrganizationCommand"/>.
/// </summary>
public class SuspendOrganizationCommandValidator : AbstractValidator<SuspendOrganizationCommand>
{
    /// <summary>
    /// Initializes validation rules for SuspendOrganizationCommand.
    /// </summary>
    public SuspendOrganizationCommandValidator()
    {
        RuleFor(x => x.Id).GreaterThan(0).WithMessage("Valid organization ID is required.");
    }
}
