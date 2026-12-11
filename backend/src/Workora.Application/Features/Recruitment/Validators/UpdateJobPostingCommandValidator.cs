using FluentValidation;
using Workora.Application.Common.Identifiers;
using Workora.Application.Common.Interfaces;
using Workora.Application.Features.Recruitment.Commands;
using Workora.Domain.Entities;
using Workora.Shared.Constants.Messages;

namespace Workora.Application.Features.Recruitment.Validators;

/// <summary>Validates <see cref="UpdateJobPostingCommand"/>.</summary>
public class UpdateJobPostingCommandValidator : AbstractValidator<UpdateJobPostingCommand>
{
    /// <summary>Initializes a new instance of the <see cref="UpdateJobPostingCommandValidator"/> class.</summary>
    /// <param name="ids">Looks the department uuid up.</param>
    public UpdateJobPostingCommandValidator(IEntityIdResolver ids)
    {
        RuleFor(x => x.Id).GreaterThan(0);
        RuleFor(x => x.DepartmentId).Cascade(CascadeMode.Stop)
            .NotEmpty().WithMessage(RecruitmentMessages.ValidDepartmentIDIsRequired)
            .MustAsync(ids.ExistsAsync<Department>).WithMessage(ReferenceMessages.DepartmentNotFound);
        RuleFor(x => x.Title).NotEmpty().WithMessage(RecruitmentMessages.JobTitleIsRequired).MaximumLength(200).WithMessage(RecruitmentMessages.TextTooLong);
        RuleFor(x => x.Description).NotEmpty().WithMessage(RecruitmentMessages.JobDescriptionIsRequired).MaximumLength(4000).WithMessage(RecruitmentMessages.TextTooLong);
        RuleFor(x => x.Requirements).NotEmpty().WithMessage(RecruitmentMessages.RequirementsAreRequired).MaximumLength(4000).WithMessage(RecruitmentMessages.TextTooLong);
        RuleFor(x => x.EmploymentType).IsInEnum();
        RuleFor(x => x.Location).NotEmpty().WithMessage(RecruitmentMessages.LocationIsRequired).MaximumLength(150).WithMessage(RecruitmentMessages.TextTooLong);
        RuleFor(x => x.ExperienceYearsMin).GreaterThanOrEqualTo(0).WithMessage(RecruitmentMessages.ExperienceCannotBeNegative);
        RuleFor(x => x.ExperienceYearsMax).GreaterThanOrEqualTo(x => x.ExperienceYearsMin).WithMessage(RecruitmentMessages.MaxExperienceCannotBeLessThan);
        RuleFor(x => x.SalaryMin).GreaterThanOrEqualTo(0).When(x => x.SalaryMin.HasValue).WithMessage(RecruitmentMessages.SalaryCannotBeNegative);
        RuleFor(x => x.SalaryMax).GreaterThanOrEqualTo(x => x.SalaryMin ?? 0).When(x => x.SalaryMax.HasValue).WithMessage(RecruitmentMessages.MaxSalaryCannotBeLessThan);
        RuleFor(x => x.Openings).GreaterThanOrEqualTo(1).WithMessage(RecruitmentMessages.OpeningsMustBeAtLeastOne)
            .LessThanOrEqualTo(500).WithMessage(RecruitmentMessages.OpeningsTooMany);
    }
}
