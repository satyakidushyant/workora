using FluentValidation;
using Workora.Application.Features.Onboarding.Commands;
using Workora.Shared.Constants.Domain;
using Workora.Shared.Constants.Messages;

namespace Workora.Application.Features.Onboarding.Validators;

/// <summary>Validates <see cref="StartOnboardingCommand"/>.</summary>
public class StartOnboardingCommandValidator : AbstractValidator<StartOnboardingCommand>
{
    /// <summary>Initializes a new instance of the <see cref="StartOnboardingCommandValidator"/> class.</summary>
    public StartOnboardingCommandValidator()
    {
        RuleFor(x => x.EmployeeId).GreaterThan(0).WithMessage(OnboardingMessages.ChooseEmployeeOfThisCompany);
        RuleFor(x => x.StartDate).NotEqual(default(DateOnly)).WithMessage(OnboardingMessages.StartDateIsRequired);
    }
}
