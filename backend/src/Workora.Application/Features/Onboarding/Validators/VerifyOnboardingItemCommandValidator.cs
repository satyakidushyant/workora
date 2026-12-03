using AutoMapper;
using FluentValidation;
using MediatR;
using Workora.Application.Features.Onboarding.Commands;

namespace Workora.Application.Features.Onboarding.Validators;

/// <summary>
/// Validator for <see cref="VerifyOnboardingItemCommand"/>.
/// </summary>
public class VerifyOnboardingItemCommandValidator : AbstractValidator<VerifyOnboardingItemCommand>
{
    /// <summary>
    /// Initializes validation rules for verifying an onboarding item.
    /// </summary>
    public VerifyOnboardingItemCommandValidator()
    {
        RuleFor(x => x.EmployeeId).GreaterThan(0).WithMessage("Valid employee ID is required.");
        RuleFor(x => x.ChecklistId).GreaterThan(0).WithMessage("Valid checklist ID is required.");
    }
}
