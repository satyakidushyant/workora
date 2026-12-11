using FluentValidation;
using Workora.Application.Features.Attendance.Queries;
using Workora.Shared.Constants.Domain;
using Workora.Shared.Constants.Messages;

namespace Workora.Application.Features.Attendance.Validators;

/// <summary>Validates <see cref="GetMyAttendanceCalendarQuery"/>.</summary>
public class GetMyAttendanceCalendarQueryValidator : AbstractValidator<GetMyAttendanceCalendarQuery>
{
    /// <summary>Initializes a new instance of the <see cref="GetMyAttendanceCalendarQueryValidator"/> class.</summary>
    public GetMyAttendanceCalendarQueryValidator()
    {
        RuleFor(x => x.Year).InclusiveBetween(AttendanceCalendarLimits.MinYear, AttendanceCalendarLimits.MaxYear)
            .WithMessage(string.Format(AttendanceMessages.CalendarYearRangeFormat, AttendanceCalendarLimits.MinYear, AttendanceCalendarLimits.MaxYear));
        RuleFor(x => x.Month).InclusiveBetween(1, 12).WithMessage(AttendanceMessages.CalendarMonthRange);
    }
}
