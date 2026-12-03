using FluentValidation;
using Workora.Application.Features.Recruitment.Commands;
using Workora.Shared.Constants.Messages;

namespace Workora.Application.Features.Recruitment.Validators;

/// <summary>
/// Validator for <see cref="ScheduleInterviewCommand"/>.
/// </summary>
public class ScheduleInterviewCommandValidator : AbstractValidator<ScheduleInterviewCommand>
{
    /// <summary>
    /// Initializes validation rules for scheduling interviews.
    /// </summary>
    public ScheduleInterviewCommandValidator()
    {
        RuleFor(x => x.CandidateId).GreaterThan(0).WithMessage(RecruitmentMessages.ValidCandidateIDIsRequired);
        RuleFor(x => x.InterviewerEmployeeId).GreaterThan(0).WithMessage(RecruitmentMessages.ValidInterviewerIDIsRequired);
        RuleFor(x => x.LocationOrLink).NotEmpty().MaximumLength(500).WithMessage(RecruitmentMessages.LocationOrMeetingLinkIsRequired);
    }
}
