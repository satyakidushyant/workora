using System.Linq.Expressions;
using FluentAssertions;
using Moq;
using Workora.Application.Common.Interfaces;
using Workora.Application.Common.Settings;
using Workora.Application.Features.SystemSettings.Commands;
using Workora.Application.Features.SystemSettings.Common;
using Workora.Application.Features.SystemSettings.DTOs;
using Workora.Application.Features.SystemSettings.Handlers;
using Workora.Application.Features.SystemSettings.Queries;
using Workora.Domain.Entities;
using Workora.Domain.Interfaces;
using Workora.Shared.Constants.Messages;
using Xunit;

namespace Workora.Application.UnitTests.Features.SystemSettings;

public class PlatformSettingTests
{
    private readonly Mock<IPlatformSettingRepository> _platform = new();
    private readonly Mock<IUnitOfWork> _unitOfWork = new();
    private readonly List<PlatformSetting> _rows = new();

    public PlatformSettingTests()
    {
        _platform.Setup(p => p.GetValuesAsync(It.IsAny<CancellationToken>())).ReturnsAsync(() =>
            _rows.Where(r => r.Value != null).ToDictionary(r => r.Key, r => r.Value!, StringComparer.OrdinalIgnoreCase));
        _platform.Setup(p => p.GetValueAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((string key, CancellationToken _) => _rows.FirstOrDefault(r => r.Key == key)?.Value);
        _platform.Setup(p => p.GetByKeyAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((string key, CancellationToken _) => _rows.FirstOrDefault(r => r.Key == key));
        _platform.Setup(p => p.AddAsync(It.IsAny<PlatformSetting>(), It.IsAny<CancellationToken>()))
            .Callback<PlatformSetting, CancellationToken>((s, _) => _rows.Add(s)).ReturnsAsync((PlatformSetting s, CancellationToken _) => s);
        _unitOfWork.Setup(u => u.SaveChangesAsync(It.IsAny<CancellationToken>())).ReturnsAsync(1);
    }

    private PlatformSettingHandlers Handler() => new(_platform.Object, _unitOfWork.Object);

    private static CompanySettingDto Item(CompanySettingsDto d, string key) => d.Groups.SelectMany(g => g.Items).Single(i => i.Key == key);

    private Task<decimal> CompanyValue(string? companyValue, CompanySetting setting)
    {
        var company = new Mock<IGenericRepository<SystemSetting>>();
        company.Setup(c => c.GetFirstOrDefaultAsync(It.IsAny<Expression<Func<SystemSetting, bool>>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(companyValue == null ? null : SystemSetting.Create(1, setting.Key, companyValue));
        return new CompanySettings(company.Object, _platform.Object).GetAsync(1, setting);
    }

    [Fact]
    public async Task A_company_uses_its_own_value_then_the_platform_default_then_the_built_in_one()
    {
        var rate = CompanySettingCatalog.OvertimeRate;
        (await CompanyValue(null, rate)).Should().Be(2m);

        _rows.Add(PlatformSetting.Create(rate.Key, "1.5"));
        (await CompanyValue(null, rate)).Should().Be(1.5m);
        (await CompanyValue("3", rate)).Should().Be(3m);
        (await CompanyValue("9", rate)).Should().Be(1.5m, "a stored value out of bounds is ignored");

        _rows[0].Change("9");
        (await CompanyValue(null, rate)).Should().Be(2m, "an unusable platform value falls back to the built-in default");
    }

    [Fact]
    public async Task The_leave_year_never_follows_the_platform()
    {
        var year = CompanySettingCatalog.LeaveFollowsFinancialYear;
        _rows.Add(PlatformSetting.Create(year.Key, "1"));
        (await CompanyValue(null, year)).Should().Be(0m);
        year.Usual("1").Should().Be(0m);
    }

    [Fact]
    public async Task The_platform_lists_every_setting_but_the_leave_year_at_the_built_in_default()
    {
        var result = await Handler().Handle(new GetPlatformSettingsQuery(), default);

        result.Data!.CanManage.Should().BeTrue();
        result.Data.Groups.Select(g => g.Name).Should().Equal("Payroll", "Overtime", "Attendance", "Expenses", "Field work", "Loans", "Recruitment", "Notifications");
        result.Data.Groups.SelectMany(g => g.Items).Should().HaveCount(CompanySettingCatalog.All.Count - 1)
            .And.OnlyContain(i => i.IsDefault && i.Value == i.DefaultValue);
    }

    [Fact]
    public async Task Defaults_are_saved_and_a_reset_keeps_the_row_without_a_value()
    {
        var saved = await Handler().Handle(new UpdatePlatformSettingsCommand(new[]
        {
            new CompanySettingValueDto("payroll.overtimeRate", 1.5m),
            new CompanySettingValueDto("loans.maxAmount", 200_000m),
        }), default);

        saved.IsSuccess.Should().BeTrue();
        saved.Message.Should().Be(SystemSettingMessages.PlatformUpdated);
        _rows.Select(r => (r.Key, r.Value)).Should().Equal(("payroll.overtimeRate", "1.5"), ("loans.maxAmount", "200000"));
        Item(saved.Data!, "loans.maxAmount").Should().Match<CompanySettingDto>(i => i.Value == 200_000m && i.DefaultValue == 1_000_000m && !i.IsDefault);

        var reset = await Handler().Handle(new UpdatePlatformSettingsCommand(new[] { new CompanySettingValueDto("loans.maxAmount", null) }), default);
        Item(reset.Data!, "loans.maxAmount").IsDefault.Should().BeTrue();
        _rows.Should().HaveCount(2);
        _rows.Single(r => r.Key == "loans.maxAmount").Value.Should().BeNull();
    }

    [Fact]
    public async Task A_bad_value_or_a_company_only_setting_saves_nothing()
    {
        var result = await Handler().Handle(new UpdatePlatformSettingsCommand(new[]
        {
            new CompanySettingValueDto("payroll.overtimeRate", 1.5m),
            new CompanySettingValueDto("leave.followsFinancialYear", 1m),
            new CompanySettingValueDto("loans.maxTenureMonths", 200m),
        }), default);

        result.IsSuccess.Should().BeFalse();
        result.Errors!.Select(e => e.Message).Should().Equal(
            string.Format(SystemSettingMessages.NoPlatformDefaultFormat, "Leave year follows the financial year"),
            string.Format(SystemSettingMessages.RangeFormat, "1", "120"));
        _rows.Should().BeEmpty();
        _unitOfWork.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }
}
