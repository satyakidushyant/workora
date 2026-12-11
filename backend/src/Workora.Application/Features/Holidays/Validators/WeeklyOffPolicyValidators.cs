using FluentValidation;
using Workora.Application.Features.Holidays.Commands;
using Workora.Shared.Constants.Domain;
using Workora.Shared.Constants.Messages;

namespace Workora.Application.Features.Holidays.Validators;

/// <summary>The rules a policy's name, days and branches follow.</summary>
internal static class WeeklyOffPolicyRules
{
    /// <summary>The longest name.</summary>
    public const int MaxNameLength = 100;

    public static void Apply<T>(AbstractValidator<T> v, Func<T, string> name, Func<T, IReadOnlyList<DayOfWeek>> days,
        Func<T, bool> alternate, Func<T, IReadOnlyList<Guid>> branches)
    {
        v.RuleFor(x => name(x)).NotEmpty().MaximumLength(MaxNameLength).WithMessage(HolidayMessages.PolicyNameRequired).OverridePropertyName("Name");
        v.RuleFor(x => days(x)).NotEmpty().WithMessage(HolidayMessages.WeeklyOffDaysRequired)
            .Must(d => d == null || d.Count <= HolidayLimits.MaxWeeklyOffDays).WithMessage(HolidayMessages.WeeklyOffDaysTooMany)
            .Must(d => d == null || d.Distinct().Count() == d.Count).WithMessage(HolidayMessages.WeeklyOffDaysRepeated)
            .Must(d => d == null || d.All(Enum.IsDefined)).WithMessage(HolidayMessages.WeeklyOffDayInvalid)
            .OverridePropertyName("Days");
        v.RuleFor(x => alternate(x)).Must((c, alt) => !alt || days(c) == null || !days(c).Contains(DayOfWeek.Saturday))
            .WithMessage(HolidayMessages.AlternateSaturdayWithSaturday).OverridePropertyName("AlternateSaturdays");
        v.RuleFor(x => branches(x)).Must(b => b == null || (b.All(id => id != Guid.Empty) && b.Distinct().Count() == b.Count))
            .WithMessage(HolidayMessages.PolicyBranchesInvalid).OverridePropertyName("BranchIds");
    }
}

/// <summary>Checks <see cref="CreateWeeklyOffPolicyCommand"/>.</summary>
public class CreateWeeklyOffPolicyCommandValidator : AbstractValidator<CreateWeeklyOffPolicyCommand>
{
    /// <summary>Initializes validation rules.</summary>
    public CreateWeeklyOffPolicyCommandValidator() =>
        WeeklyOffPolicyRules.Apply(this, x => x.Name, x => x.Days, x => x.AlternateSaturdays, x => x.BranchIds);
}

/// <summary>Checks <see cref="UpdateWeeklyOffPolicyCommand"/>.</summary>
public class UpdateWeeklyOffPolicyCommandValidator : AbstractValidator<UpdateWeeklyOffPolicyCommand>
{
    /// <summary>Initializes validation rules.</summary>
    public UpdateWeeklyOffPolicyCommandValidator()
    {
        RuleFor(x => x.Id).NotEmpty().WithMessage(HolidayMessages.PolicyNotFound);
        WeeklyOffPolicyRules.Apply(this, x => x.Name, x => x.Days, x => x.AlternateSaturdays, x => x.BranchIds);
    }
}
