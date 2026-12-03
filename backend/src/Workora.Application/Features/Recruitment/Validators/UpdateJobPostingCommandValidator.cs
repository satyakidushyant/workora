using FluentValidation;
using Workora.Application.Features.Recruitment.Commands;
using Workora.Shared.Constants.Messages;

namespace Workora.Application.Features.Recruitment.Validators;

/// <summary>
/// Validator for <see cref="UpdateJobPostingCommand"/>.
/// </summary>
public class UpdateJobPostingCommandValidator : AbstractValidator<UpdateJobPostingCommand>
{
    /// <summary>
    /// Initializes validation rules for updating a job posting.
    /// </summary>
    public UpdateJobPostingCommandValidator()
    {
        RuleFor(x => x.Id).GreaterThan(0).WithMessage(RecruitmentMessages.ValidJobPostingIDIsRequired);
        RuleFor(x => x.DepartmentId).GreaterThan(0).WithMessage(RecruitmentMessages.ValidDepartmentIDIsRequired);
        RuleFor(x => x.Title).NotEmpty().MaximumLength(200).WithMessage(RecruitmentMessages.JobTitleIsRequired);
    }
}
