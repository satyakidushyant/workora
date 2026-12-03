using FluentValidation;
using Workora.Domain.Entities;

namespace Workora.Application.Features.Shifts.Common;

/// <summary>
/// Timing rules shared by the create and update shift validators.
/// </summary>
public static class ShiftRules
{
    /// <summary>
    /// Adds the start/end, grace and break rules for a shift definition. Failures name the field they belong to.
    /// </summary>
    public static void AddTimingRules<T>(
        AbstractValidator<T> validator,
        Func<T, TimeOnly> start,
        Func<T, TimeOnly> end,
        Func<T, bool> spansMidnight,
        Func<T, int> grace,
        Func<T, int> breakMinutes)
    {
        validator.RuleFor(x => x).Custom((x, ctx) =>
        {
            var s = start(x);
            var e = end(x);
            if (e == s)
            {
                ctx.AddFailure("EndTime", "The shift cannot start and end at the same time.");
            }
            else if (spansMidnight(x) && e > s)
            {
                ctx.AddFailure("EndTime", "A shift that ends the next day must end earlier than it starts (for example 22:00 to 06:00).");
            }
            else if (!spansMidnight(x) && e < s)
            {
                ctx.AddFailure("EndTime", "The end time is before the start time. Tick \"Ends the next day\" for a night shift.");
            }

            if (grace(x) is < 0 or > 240)
            {
                ctx.AddFailure("GracePeriodMinutes", "Grace period must be between 0 and 240 minutes.");
            }

            var brk = breakMinutes(x);
            if (brk < 0)
            {
                ctx.AddFailure("BreakMinutes", "The break cannot be negative.");
            }
            else if (e != s && brk >= Shift.DurationMinutes(s, e, spansMidnight(x)))
            {
                ctx.AddFailure("BreakMinutes", "The break must be shorter than the shift.");
            }
        });
    }
}
