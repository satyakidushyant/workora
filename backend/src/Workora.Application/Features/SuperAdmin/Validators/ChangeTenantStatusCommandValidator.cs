using FluentValidation;
using Workora.Application.Features.SuperAdmin.Commands;
using Workora.Domain.Enums;
using Workora.Shared.Constants.Domain;
using Workora.Shared.Constants.Messages;

namespace Workora.Application.Features.SuperAdmin.Validators;

/// <summary>
/// Validator for <see cref="ChangeTenantStatusCommand"/>: suspending or cancelling needs a reason (FR-02.4).
/// </summary>
public class ChangeTenantStatusCommandValidator : AbstractValidator<ChangeTenantStatusCommand>
{
    /// <summary>
    /// Initializes the validation rules.
    /// </summary>
    public ChangeTenantStatusCommandValidator()
    {
        RuleFor(x => x.Reason)
            .Must(r => !string.IsNullOrWhiteSpace(r) && r.Trim().Length >= OrganizationLimits.StatusReasonMinLength)
            .WithMessage(PlatformMessages.StatusReasonRequired)
            .MaximumLength(OrganizationLimits.StatusReasonMaxLength).WithMessage(PlatformMessages.StatusReasonTooLong)
            .When(x => x.Action is TenantStatusAction.Suspend or TenantStatusAction.Cancel);
    }
}
