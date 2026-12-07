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

    /// <summary>
    /// Half-day and full-day hours, each optional: more than 0, the half day shorter than the shift, the full day no
    /// longer than it, and the half day fewer than the full day when both are set.
    /// </summary>
    public static void AddDayThresholdRules<T>(
        AbstractValidator<T> validator,
        Func<T, TimeOnly> start,
        Func<T, TimeOnly> end,
        Func<T, bool> spansMidnight,
        Func<T, decimal?> halfDayHours,
        Func<T, decimal?> fullDayHours)
    {
        validator.RuleFor(x => x).Custom((x, ctx) =>
        {
            if (start(x) == end(x))
            {
                return;
            }

            var length = Shift.DurationMinutes(start(x), end(x), spansMidnight(x)) / 60m;
            var half = halfDayHours(x);
            var full = fullDayHours(x);
            if (half is decimal h && (h <= 0 || h >= length))
            {
                ctx.AddFailure("HalfDayHours", ShiftMessages.HalfDayHoursOutOfRange);
            }

            if (full is decimal f && (f <= 0 || f > length))
            {
                ctx.AddFailure("FullDayHours", ShiftMessages.FullDayHoursOutOfRange);
            }

            if (half is decimal h2 && full is decimal f2 && h2 >= f2)
            {
                ctx.AddFailure("HalfDayHours", ShiftMessages.HalfDayMustBeBelowFullDay);
            }
        });
    }
}
