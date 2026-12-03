using FluentValidation;
using Workora.Application.Features.Recruitment.Commands;
using Workora.Shared.Constants.Messages;

namespace Workora.Application.Features.Recruitment.Validators;

/// <summary>Validates <see cref="ScheduleInterviewCommand"/>.</summary>
public class ScheduleInterviewCommandValidator : AbstractValidator<ScheduleInterviewCommand>
{
    /// <summary>Initializes a new instance of the <see cref="ScheduleInterviewCommandValidator"/> class.</summary>
    public ScheduleInterviewCommandValidator()
    {
        RuleFor(x => x.CandidateId).GreaterThan(0);
        RuleFor(x => x.InterviewerEmployeeId).GreaterThan(0).WithMessage(RecruitmentMessages.ValidInterviewerIDIsRequired);
        RuleFor(x => x.ScheduledAt).NotEqual(default(DateTimeOffset)).WithMessage(RecruitmentMessages.ScheduledTimeIsRequired);
        RuleFor(x => x.LocationOrLink).NotEmpty().WithMessage(RecruitmentMessages.LocationOrMeetingLinkIsRequired).MaximumLength(500).WithMessage(RecruitmentMessages.TextTooLong);
    }
}
