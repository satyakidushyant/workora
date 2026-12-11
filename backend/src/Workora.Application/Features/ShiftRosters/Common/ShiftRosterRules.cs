using FluentValidation;
using Workora.Shared.Constants.Domain;
using Workora.Shared.Constants.Messages;

namespace Workora.Application.Features.ShiftRosters.Common;

/// <summary>
/// Field rules shared by the create and update roster validators.
/// </summary>
public static class ShiftRosterRules
{
    /// <summary>
    /// Adds the name, description and cycle rules: 1 to 56 days with at least one shift.
    /// </summary>
    public static void AddFieldRules<T>(AbstractValidator<T> validator, Func<T, string> name, Func<T, string?> description, Func<T, List<int?>> days)
    {
        validator.RuleFor(x => name(x)).NotEmpty().WithMessage(ShiftRosterMessages.NameRequired)
            .MaximumLength(RosterLimits.NameMaxLength).WithMessage(string.Format(ShiftRosterMessages.NameTooLongFormat, RosterLimits.NameMaxLength))
            .OverridePropertyName("Name");
        validator.RuleFor(x => description(x)).MaximumLength(RosterLimits.DescriptionMaxLength)
            .WithMessage(string.Format(ShiftRosterMessages.DescriptionTooLongFormat, RosterLimits.DescriptionMaxLength))
            .OverridePropertyName("Description");
        validator.RuleFor(x => days(x)).Cascade(CascadeMode.Stop)
            .NotNull().WithMessage(ShiftRosterMessages.DaysRequired)
            .Must(d => d.Count is >= RosterLimits.MinCycleDays and <= RosterLimits.MaxCycleDays)
            .WithMessage(string.Format(ShiftRosterMessages.CycleLengthFormat, RosterLimits.MinCycleDays, RosterLimits.MaxCycleDays))
            .Must(d => d.Any(s => s != null)).WithMessage(ShiftRosterMessages.NeedsWorkingDay)
            .Must(d => d.All(s => s == null || s > 0)).WithMessage(ShiftRosterMessages.ShiftNotAvailable)
            .OverridePropertyName("Days");
    }
}
