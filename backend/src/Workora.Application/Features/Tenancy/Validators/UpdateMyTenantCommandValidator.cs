using FluentValidation;
using MediatR;
using Workora.Application.Features.Tenancy.Commands;

namespace Workora.Application.Features.Tenancy.Validators;

/// <summary>
/// Validator for <see cref="UpdateMyTenantCommand"/>.
/// </summary>
public class UpdateMyTenantCommandValidator : AbstractValidator<UpdateMyTenantCommand>
{
    /// <summary>
    /// Initializes a new instance of the <see cref="UpdateMyTenantCommandValidator"/> class.
    /// </summary>
    public UpdateMyTenantCommandValidator()
    {
        RuleFor(x => x.Name).NotEmpty().MaximumLength(150);
        RuleFor(x => x.PrimaryEmail).NotEmpty().EmailAddress().MaximumLength(150);
        RuleFor(x => x.Phone).MaximumLength(30);
        RuleFor(x => x.LegalName).MaximumLength(200);
    }
}
