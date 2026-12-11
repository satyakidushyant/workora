using FluentAssertions;
using Workora.Application.Features.Holidays.Commands;
using Workora.Application.Features.Holidays.DTOs;
using Workora.Application.Features.Holidays.Validators;
using Workora.Application.Features.Leave.Common;
using Workora.Domain.Enums;
using Workora.Shared.Constants.Messages;
using Xunit;

namespace Workora.Application.UnitTests.Features.Holidays;

public class HolidayRulesTests
{
    [Fact]
    public void Weekly_days_off_are_written_monday_first_and_read_back()
    {
        var value = WeeklyOff.Format([DayOfWeek.Sunday, DayOfWeek.Saturday], alternateSaturdays: false);
        value.Should().Be("Saturday,Sunday");
        WeeklyOff.Parse(value).Days.Should().Equal(DayOfWeek.Sunday, DayOfWeek.Saturday);

        var alt = WeeklyOff.Parse(WeeklyOff.Format([DayOfWeek.Sunday], alternateSaturdays: true));
        alt.Days.Should().Equal(DayOfWeek.Sunday);
        alt.AlternateSaturdays.Should().BeTrue();
        alt.IsOff(new DateOnly(2026, 12, 12)).Should().BeTrue(); // 2nd Saturday
        alt.IsOff(new DateOnly(2026, 12, 5)).Should().BeFalse(); // 1st Saturday
    }

    [Fact]
    public void Alternate_saturdays_mean_nothing_when_saturday_is_always_off()
    {
        WeeklyOff.Parse("Saturday,Sunday,AlternateSaturday").AlternateSaturdays.Should().BeFalse();
    }

    [Fact]
    public void Weekly_days_off_need_one_to_six_distinct_days()
    {
        var v = new UpdateWeeklyOffCommandValidator();
        v.Validate(new UpdateWeeklyOffCommand([], false)).Errors.Should().Contain(e => e.ErrorMessage == HolidayMessages.WeeklyOffDaysRequired);
        v.Validate(new UpdateWeeklyOffCommand(Enum.GetValues<DayOfWeek>(), false)).Errors.Should().Contain(e => e.ErrorMessage == HolidayMessages.WeeklyOffDaysTooMany);
        v.Validate(new UpdateWeeklyOffCommand([DayOfWeek.Sunday, DayOfWeek.Sunday], false)).Errors.Should().Contain(e => e.ErrorMessage == HolidayMessages.WeeklyOffDaysRepeated);
        v.Validate(new UpdateWeeklyOffCommand([(DayOfWeek)9], false)).Errors.Should().Contain(e => e.ErrorMessage == HolidayMessages.WeeklyOffDayInvalid);
        v.Validate(new UpdateWeeklyOffCommand([DayOfWeek.Saturday, DayOfWeek.Sunday], true)).Errors.Should().Contain(e => e.ErrorMessage == HolidayMessages.AlternateSaturdayWithSaturday);
        v.Validate(new UpdateWeeklyOffCommand([DayOfWeek.Sunday], true)).IsValid.Should().BeTrue();
    }

    [Fact]
    public void A_holiday_needs_a_name_a_sensible_date_and_a_known_kind()
    {
        var v = new CreateHolidayCommandValidator();
        v.Validate(new CreateHolidayCommand("Diwali", new DateOnly(2026, 11, 8), HolidayType.Public, null, null)).IsValid.Should().BeTrue();
        var bad = v.Validate(new CreateHolidayCommand(" ", new DateOnly(1999, 1, 1), (HolidayType)9, Guid.Empty, new string('x', 501)));
        bad.Errors.Select(e => e.ErrorMessage).Should().Contain(new[]
        {
            HolidayMessages.NameRequired, HolidayMessages.DateOutOfRange, HolidayMessages.TypeInvalid, HolidayMessages.BranchNotFound, HolidayMessages.DescriptionTooLong
        });
    }

    [Fact]
    public void An_import_is_one_to_a_hundred_valid_holidays()
    {
        var v = new ImportHolidaysCommandValidator();
        var one = new HolidayRequest("Holi", new DateOnly(2027, 3, 22), HolidayType.Public, null, null);
        v.Validate(new ImportHolidaysCommand([])).Errors.Should().Contain(e => e.ErrorMessage == HolidayMessages.ImportEmpty);
        v.Validate(new ImportHolidaysCommand(Enumerable.Repeat(one, 101).ToList())).Errors.Should().Contain(e => e.ErrorMessage == HolidayMessages.ImportTooLong);
        v.Validate(new ImportHolidaysCommand([one, one with { Name = "" }])).Errors.Should().ContainSingle(e => e.ErrorMessage == HolidayMessages.NameRequired);
    }
}
