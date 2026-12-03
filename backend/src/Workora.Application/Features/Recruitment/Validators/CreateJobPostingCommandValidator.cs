using FluentValidation;
using Workora.Application.Features.Recruitment.Commands;
using Workora.Shared.Constants.Messages;

namespace Workora.Application.Features.Recruitment.Validators;

/// <summary>
/// Validator for <see cref="CreateJobPostingCommand"/>.
/// </summary>
public class CreateJobPostingCommandValidator : AbstractValidator<CreateJobPostingCommand>
{
    /// <summary>
    /// Initializes validation rules for job posting creation.
    /// </summary>
    public CreateJobPostingCommandValidator()
    {
        RuleFor(x => x.CompanyId).GreaterThan(0).WithMessage(RecruitmentMessages.ValidCompanyIDIsRequired);
        RuleFor(x => x.DepartmentId).GreaterThan(0).WithMessage(RecruitmentMessages.ValidDepartmentIDIsRequired);
        RuleFor(x => x.Title).NotEmpty().MaximumLength(200).WithMessage(RecruitmentMessages.JobTitleIsRequired);
        RuleFor(x => x.Description).NotEmpty().WithMessage(RecruitmentMessages.JobDescriptionIsRequired);
        RuleFor(x => x.Requirements).NotEmpty().WithMessage(RecruitmentMessages.RequirementsAreRequired);
        RuleFor(x => x.Location).NotEmpty().MaximumLength(150).WithMessage(RecruitmentMessages.LocationIsRequired);
        RuleFor(x => x.ExperienceYearsMax).GreaterThanOrEqualTo(x => x.ExperienceYearsMin).WithMessage(RecruitmentMessages.MaxExperienceCannotBeLessThan);
    }
}
