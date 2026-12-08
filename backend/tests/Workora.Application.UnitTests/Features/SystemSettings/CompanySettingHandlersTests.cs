using FluentAssertions;
using Moq;
using Workora.Application.Common.Interfaces;
using Workora.Application.Features.SystemSettings.Commands;
using Workora.Application.Features.SystemSettings.DTOs;
using Workora.Application.Features.SystemSettings.Handlers;
using Workora.Application.Features.SystemSettings.Queries;
using Workora.Domain.Entities;
using Workora.Domain.Interfaces;
using Workora.Shared.Constants.Authorization;
using Workora.Shared.Constants.Messages;
using Xunit;

namespace Workora.Application.UnitTests.Features.SystemSettings;

public class CompanySettingHandlersTests
{
    private const int Company = 3;
    private readonly Mock<ISystemSettingRepository> _repo = new();
    private readonly Mock<IUnitOfWork> _unitOfWork = new();
    private readonly Mock<ITenantContext> _tenant = new();
    private readonly Mock<ICurrentUserService> _user = new();
    private readonly List<SystemSetting> _stored = new();

    public CompanySettingHandlersTests()
    {
        _tenant.Setup(t => t.HasTenant).Returns(true);
        _tenant.Setup(t => t.CompanyId).Returns(Company);
        _tenant.Setup(t => t.AllowedCompanyIds).Returns(new[] { Company });
        _user.Setup(u => u.HasPermission(PolicyNames.Settings.Manage)).Returns(true);
        _repo.Setup(r => r.GetCompanySettingsAsync(Company, null, It.IsAny<CancellationToken>())).ReturnsAsync(() => _stored.ToList());
        _repo.Setup(r => r.GetByKeyAsync(Company, It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((int _, string key, CancellationToken _) => _stored.FirstOrDefault(s => s.Key == key));
        _repo.Setup(r => r.AddAsync(It.IsAny<SystemSetting>(), It.IsAny<CancellationToken>()))
            .Callback<SystemSetting, CancellationToken>((s, _) => _stored.Add(s)).ReturnsAsync((SystemSetting s, CancellationToken _) => s);
        _repo.Setup(r => r.Remove(It.IsAny<SystemSetting>())).Callback<SystemSetting>(s => _stored.Remove(s));
        _unitOfWork.Setup(u => u.SaveChangesAsync(It.IsAny<CancellationToken>())).ReturnsAsync(1);
        _platform.Setup(p => p.GetValuesAsync(It.IsAny<CancellationToken>())).ReturnsAsync(() => _platformValues);
    }

    private Dictionary<string, string> _platformValues = new(StringComparer.OrdinalIgnoreCase);

    private readonly Mock<IPlatformSettingRepository> _platform = new();

    private CompanySettingHandlers Handler() => new(_repo.Object, _unitOfWork.Object, _tenant.Object, _user.Object, new Mock<ILeaveRequestRepository>().Object, _platform.Object);

    private static CompanySettingDto Item(CompanySettingsDto d, string key) => d.Groups.SelectMany(g => g.Items).Single(i => i.Key == key);

    [Fact]
    public async Task Without_stored_values_every_setting_shows_its_default()
    {
        _stored.Add(SystemSetting.Create(Company, "WeeklyOffPolicy", "Sunday"));

        var result = await Handler().Handle(new GetCompanySettingsQuery(), default);

        result.Data!.CanManage.Should().BeTrue();
        result.Data.Groups.Select(g => g.Name).Should().Equal("Payroll", "Overtime", "Attendance", "Leave", "Expenses", "Field work", "Loans", "Recruitment", "Notifications");
        Item(result.Data, "loans.maxAmount").Value.Should().Be(1_000_000m);
        result.Data.Groups.SelectMany(g => g.Items).Should().OnlyContain(i => i.IsDefault);
    }

    [Fact]
    public async Task Values_are_saved_and_a_null_value_goes_back_to_the_default()
    {
        var saved = await Handler().Handle(new UpdateCompanySettingsCommand(new[]
        {
            new CompanySettingValueDto("payroll.overtimeRate", 1.5m),
            new CompanySettingValueDto("LOANS.maxTenureMonths", 24m),
        }), default);

        saved.IsSuccess.Should().BeTrue();
        _stored.Select(s => (s.Key, s.Value)).Should().BeEquivalentTo(new[] { ("payroll.overtimeRate", "1.5"), ("loans.maxTenureMonths", "24") });
        _stored.Should().OnlyContain(s => s.CompanyId == Company);
        Item(saved.Data!, "loans.maxTenureMonths").IsDefault.Should().BeFalse();

        var reset = await Handler().Handle(new UpdateCompanySettingsCommand(new[] { new CompanySettingValueDto("loans.maxTenureMonths", null) }), default);
        Item(reset.Data!, "loans.maxTenureMonths").Value.Should().Be(60m);
        _stored.Select(s => s.Key).Should().Equal("payroll.overtimeRate");
    }

    [Fact]
    public async Task A_platform_default_is_the_usual_value_until_the_company_chooses_its_own()
    {
        _platformValues = new(StringComparer.OrdinalIgnoreCase) { ["loans.maxAmount"] = "200000", ["leave.followsFinancialYear"] = "1" };

        var result = await Handler().Handle(new GetCompanySettingsQuery(), default);
        Item(result.Data!, "loans.maxAmount").Should().Match<CompanySettingDto>(i => i.Value == 200_000m && i.DefaultValue == 200_000m && i.IsDefault);
        Item(result.Data!, "leave.followsFinancialYear").Value.Should().Be(0m);

        var own = await Handler().Handle(new UpdateCompanySettingsCommand(new[] { new CompanySettingValueDto("loans.maxAmount", 300_000m) }), default);
        Item(own.Data!, "loans.maxAmount").Should().Match<CompanySettingDto>(i => i.Value == 300_000m && i.DefaultValue == 200_000m && !i.IsDefault);
    }

    [Fact]
    public async Task One_bad_value_saves_nothing()
    {
        var result = await Handler().Handle(new UpdateCompanySettingsCommand(new[]
        {
            new CompanySettingValueDto("payroll.overtimeRate", 1.5m),
            new CompanySettingValueDto("overtime.maxDaysBack", 400m),
            new CompanySettingValueDto("recruitment.offerLinkDays", 2.5m),
            new CompanySettingValueDto("WeeklyOffPolicy", 1m),
        }), default);

        result.IsSuccess.Should().BeFalse();
        result.Errors!.Select(e => e.Field).Should().Equal("overtime.maxDaysBack", "recruitment.offerLinkDays", "WeeklyOffPolicy");
        result.Errors![0].Message.Should().Be(string.Format(SystemSettingMessages.RangeFormat, "1", "365"));
        _stored.Should().BeEmpty();
        _unitOfWork.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Without_a_company_nothing_is_read()
    {
        _tenant.Setup(t => t.CompanyId).Returns((int?)null);
        _tenant.Setup(t => t.AllowedCompanyIds).Returns(Array.Empty<int>());

        (await Handler().Handle(new GetCompanySettingsQuery(), default)).Message.Should().Be(SystemSettingMessages.NoCompany);
        _repo.Verify(r => r.GetCompanySettingsAsync(It.IsAny<int>(), It.IsAny<string?>(), It.IsAny<CancellationToken>()), Times.Never);
    }
}
