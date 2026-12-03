using FluentValidation;
using MediatR;
using Workora.Application.Features.SuperAdmin.Commands;
using Workora.Shared.Constants;

namespace Workora.Application.Features.SuperAdmin.Validators;

/// <summary>
/// Validator for <see cref="SetTenantModuleOverridesCommand"/>.
/// </summary>
public class SetTenantModuleOverridesCommandValidator : AbstractValidator<SetTenantModuleOverridesCommand>
{
    /// <summary>
    /// Initializes a new instance of the <see cref="SetTenantModuleOverridesCommandValidator"/> class.
    /// </summary>
    public SetTenantModuleOverridesCommandValidator()
    {
        RuleFor(x => x.Overrides).NotNull();
        RuleForEach(x => x.Overrides)
            .Must(o => ModuleCodes.IsKnown(o.ModuleCode.Trim().ToUpperInvariant()))
            .WithMessage(o => "Unknown module code.");
        RuleFor(x => x.Overrides)
            .Must(list => list.Select(o => o.ModuleCode.Trim().ToUpperInvariant()).Distinct().Count() == list.Count)
            .WithMessage("Each module may appear only once.");
    }
}
