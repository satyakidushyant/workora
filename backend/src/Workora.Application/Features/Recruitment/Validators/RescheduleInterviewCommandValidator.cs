using FluentValidation;
using Workora.Application.Features.Recruitment.Commands;
using Workora.Shared.Constants.Messages;

namespace Workora.Application.Features.Recruitment.Validators;

/// <summary>Validates <see cref="RescheduleInterviewCommand"/>.</summary>
public class RescheduleInterviewCommandValidator : AbstractValidator<RescheduleInterviewCommand>
{
    /// <summary>Initializes a new instance of the <see cref="RescheduleInterviewCommandValidator"/> class.</summary>
    public RescheduleInterviewCommandValidator()
    {
        RuleFor(x => x.Id).GreaterThan(0);
        RuleFor(x => x.InterviewerEmployeeId).GreaterThan(0).WithMessage(RecruitmentMessages.ValidInterviewerIDIsRequired);
        RuleFor(x => x.ScheduledAt).NotEqual(default(DateTimeOffset)).WithMessage(RecruitmentMessages.ScheduledTimeIsRequired);
        RuleFor(x => x.LocationOrLink).NotEmpty().WithMessage(RecruitmentMessages.LocationOrMeetingLinkIsRequired).MaximumLength(500).WithMessage(RecruitmentMessages.TextTooLong);
    }
}
