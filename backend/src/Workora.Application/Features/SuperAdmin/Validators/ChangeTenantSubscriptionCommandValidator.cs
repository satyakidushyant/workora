using FluentValidation;
using MediatR;
using Workora.Application.Features.SuperAdmin.Commands;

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
        RuleFor(x => x.Status).Must(s => s is "Active" or "Trial").WithMessage("Status must be Active or Trial.");
        RuleFor(x => x.EndDate).NotNull().When(x => x.Status == "Trial").WithMessage("A trial needs an end date.");
        RuleFor(x => x.SeatLimit).GreaterThan(0).When(x => x.SeatLimit.HasValue);
        RuleFor(x => x.CompanyLimit).GreaterThan(0).When(x => x.CompanyLimit.HasValue);
    }
}
