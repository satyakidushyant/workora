using FluentValidation;
using Workora.Application.Features.SystemSettings.Commands;
using Workora.Shared.Constants.Messages;

namespace Workora.Application.Features.SystemSettings.Validators;

/// <summary>Checks <see cref="UpdateCompanySettingsCommand"/>; each value is checked against its setting by the handler.</summary>
public class UpdateCompanySettingsCommandValidator : AbstractValidator<UpdateCompanySettingsCommand>
{
    /// <summary>Initializes the rules.</summary>
    public UpdateCompanySettingsCommandValidator() =>
        RuleFor(x => x.Values).NotEmpty().WithMessage(SystemSettingMessages.NothingToSave);
}

/// <summary>Checks <see cref="UpdatePlatformSettingsCommand"/>; each value is checked against its setting by the handler.</summary>
public class UpdatePlatformSettingsCommandValidator : AbstractValidator<UpdatePlatformSettingsCommand>
{
    /// <summary>Initializes the rules.</summary>
    public UpdatePlatformSettingsCommandValidator() =>
        RuleFor(x => x.Values).NotEmpty().WithMessage(SystemSettingMessages.NothingToSave);
}
