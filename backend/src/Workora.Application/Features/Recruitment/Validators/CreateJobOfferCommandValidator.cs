using AutoMapper;
using FluentValidation;
using MediatR;
using Workora.Application.Features.Recruitment.Commands;

namespace Workora.Application.Features.Recruitment.Validators;

/// <summary>
/// Validator for <see cref="CreateJobOfferCommand"/>.
/// </summary>
public class CreateJobOfferCommandValidator : AbstractValidator<CreateJobOfferCommand>
{
    /// <summary>
    /// Initializes validation rules for creating a job offer.
    /// </summary>
    public CreateJobOfferCommandValidator()
    {
        RuleFor(x => x.CandidateId).GreaterThan(0).WithMessage("Valid candidate ID is required.");
        RuleFor(x => x.OfferedSalary).GreaterThan(0).WithMessage("Offered salary must be greater than zero.");
        RuleFor(x => x.ExpiryDate).Must((cmd, exp) => exp >= DateOnly.FromDateTime(DateTime.UtcNow)).WithMessage("Expiry date cannot be in the past.");
    }
}
