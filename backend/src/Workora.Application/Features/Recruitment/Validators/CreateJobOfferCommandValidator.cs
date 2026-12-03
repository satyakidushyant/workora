using FluentValidation;
using Workora.Application.Features.Recruitment.Commands;
using Workora.Shared.Constants.Messages;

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
        RuleFor(x => x.CandidateId).GreaterThan(0).WithMessage(RecruitmentMessages.ValidCandidateIDIsRequired);
        RuleFor(x => x.OfferedSalary).GreaterThan(0).WithMessage(RecruitmentMessages.OfferedSalaryMustBeGreaterThan);
        RuleFor(x => x.ExpiryDate).Must((cmd, exp) => exp >= DateOnly.FromDateTime(DateTime.UtcNow)).WithMessage(RecruitmentMessages.ExpiryDateCannotBeInPast);
    }
}
