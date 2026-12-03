using FluentValidation;
using Workora.Application.Features.Onboarding.Queries;
using Workora.Shared.Constants.Messages;

namespace Workora.Application.Features.Onboarding.Validators;

/// <summary>
/// Validator for <see cref="GetEmployeeOnboardingStateQuery"/>.
/// </summary>
public class GetEmployeeOnboardingStateQueryValidator : AbstractValidator<GetEmployeeOnboardingStateQuery>
{
    /// <summary>
    /// Initializes validation rules for getting employee onboarding state.
    /// </summary>
    public GetEmployeeOnboardingStateQueryValidator()
    {
        RuleFor(x => x.EmployeeId).GreaterThan(0).WithMessage(OnboardingMessages.ValidEmployeeIDIsRequired);
    }
}
