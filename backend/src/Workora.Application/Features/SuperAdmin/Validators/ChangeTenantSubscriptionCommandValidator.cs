using FluentValidation;
using Workora.Application.Features.SuperAdmin.Commands;
using Workora.Shared.Constants.Messages;

namespace Workora.Application.Features.SuperAdmin.Validators;

/// <summary>
/// Validator for <see cref="ChangeTenantSubscriptionCommand"/>.
/// </summary>
public class ChangeTenantSubscriptionCommandValidator : AbstractValidator<ChangeTenantSubscriptionCommand>
{
    /// <summary>
    /// Initializes a new instance of the <see cref="ChangeTenantSubscriptionCommandValidator"/> class.
    /// </summary>
    public ChangeTenantSubscriptionCommandValidator()
    {
        RuleFor(x => x.PlanId).GreaterThan(0);
        RuleFor(x => x.Status).Must(s => s is "Active" or "Trial").WithMessage(PlatformMessages.StatusMustBeActiveOrTrial);
        RuleFor(x => x.EndDate).NotNull().When(x => x.Status == "Trial").WithMessage(PlatformMessages.TrialNeedsEndDate);
        RuleFor(x => x.SeatLimit).GreaterThan(0).When(x => x.SeatLimit.HasValue);
        RuleFor(x => x.CompanyLimit).GreaterThan(0).When(x => x.CompanyLimit.HasValue);
    }
}
