using FluentValidation;
using Workora.Application.Features.SuperAdmin.Commands;
using Workora.Shared.Constants.Authorization;
using Workora.Shared.Constants.Messages;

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
            .WithMessage(o => PlatformMessages.UnknownModuleCode);
        RuleFor(x => x.Overrides)
            .Must(list => list.Select(o => o.ModuleCode.Trim().ToUpperInvariant()).Distinct().Count() == list.Count)
            .WithMessage(PlatformMessages.EachModuleMayAppearOnlyOnce);
    }
}
