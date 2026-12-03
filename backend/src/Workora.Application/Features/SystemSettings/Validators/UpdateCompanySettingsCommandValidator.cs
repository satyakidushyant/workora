using FluentValidation;
using Workora.Application.Features.SystemSettings.Commands;
using Workora.Shared.Constants.Messages;

namespace Workora.Application.Features.SystemSettings.Validators;

/// <summary>
/// Validator for <see cref="UpdateCompanySettingsCommand"/>.
/// </summary>
public class UpdateCompanySettingsCommandValidator : AbstractValidator<UpdateCompanySettingsCommand>
{
    /// <summary>
    /// Initializes validation rules for settings updates.
    /// </summary>
    public UpdateCompanySettingsCommandValidator()
    {
        RuleFor(x => x.CompanyId).GreaterThan(0).WithMessage(SystemSettingMessages.ValidCompanyIDIsRequired);
        RuleFor(x => x.Settings).NotEmpty().WithMessage(SystemSettingMessages.AtLeastOneSettingParameterIs);
    }
}
