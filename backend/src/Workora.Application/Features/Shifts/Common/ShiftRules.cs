using FluentValidation;
using Workora.Domain.Entities;
using Workora.Shared.Constants.Messages;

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
                ctx.AddFailure("EndTime", ShiftMessages.ShiftCannotStartAndEndAt);
            }
            else if (spansMidnight(x) && e > s)
            {
                ctx.AddFailure("EndTime", ShiftMessages.ShiftThatEndsNextDayMust);
            }
            else if (!spansMidnight(x) && e < s)
            {
                ctx.AddFailure("EndTime", ShiftMessages.EndTimeIsBeforeStartTime);
            }

            if (grace(x) is < 0 or > 240)
            {
                ctx.AddFailure("GracePeriodMinutes", ShiftMessages.GracePeriodMustBeBetween0);
            }

            var brk = breakMinutes(x);
            if (brk < 0)
            {
                ctx.AddFailure("BreakMinutes", ShiftMessages.BreakCannotBeNegative);
            }
            else if (e != s && brk >= Shift.DurationMinutes(s, e, spansMidnight(x)))
            {
                ctx.AddFailure("BreakMinutes", ShiftMessages.BreakMustBeShorterThanShift);
            }
        });
    }
}
