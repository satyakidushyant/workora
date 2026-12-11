using System.Linq.Expressions;
using FluentAssertions;
using Moq;
using Workora.Application.Common.Interfaces;
using Workora.Application.Features.Holidays.Commands;
using Workora.Application.Features.Holidays.DTOs;
using Workora.Application.Features.Holidays.Handlers;
using Workora.Domain.Entities;
using Workora.Domain.Enums;
using Workora.Domain.Interfaces;
using Workora.Shared.Constants.Messages;
using Xunit;

namespace Workora.Application.UnitTests.Features.Holidays;

public class HolidayCommandHandlersTests
{
    private const int Company = 3;
    private readonly Mock<IHolidayRepository> _holidays = new();
    private readonly Mock<IBranchRepository> _branches = new();
    private readonly Mock<IGenericRepository<SystemSetting>> _settings = new();
    private readonly Mock<IUnitOfWork> _unitOfWork = new();
    private readonly Mock<ITenantContext> _tenant = new();
    private readonly List<Holiday> _added = new();

    public HolidayCommandHandlersTests()
    {
        _tenant.Setup(t => t.HasTenant).Returns(true);
        _tenant.Setup(t => t.CompanyId).Returns(Company);
        _tenant.Setup(t => t.AllowedCompanyIds).Returns(new[] { Company });
        _holidays.Setup(h => h.AddAsync(It.IsAny<Holiday>(), It.IsAny<CancellationToken>()))
            .Callback<Holiday, CancellationToken>((h, _) => _added.Add(h)).ReturnsAsync((Holiday h, CancellationToken _) => h);
        _holidays.Setup(h => h.GetDetailAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>())).ReturnsAsync(() => _added.LastOrDefault());
    }

    private HolidayCommandHandlers Handler() => new(_holidays.Object, _branches.Object, _settings.Object, _unitOfWork.Object, _tenant.Object);

    private void Clash(DateOnly date, string name) =>
        _holidays.Setup(h => h.FindClashAsync(Company, date, It.IsAny<int?>(), It.IsAny<int?>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Holiday.Create(Company, name, date));

    [Fact]
    public async Task A_holiday_goes_to_the_active_company()
    {
        var result = await Handler().Handle(new CreateHolidayCommand("  Diwali ", new DateOnly(2026, 11, 8), HolidayType.Public, null, " "), CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        _added.Should().ContainSingle().Which.Should().Match<Holiday>(h => h.CompanyId == Company && h.Name == "Diwali" && h.Description == null);
    }

    [Fact]
    public async Task A_clash_is_refused_on_the_date_and_names_the_holiday_already_there()
    {
        var date = new DateOnly(2026, 11, 8);
        Clash(date, "Deepavali");

        var result = await Handler().Handle(new CreateHolidayCommand("Diwali", date, HolidayType.Public, null, null), CancellationToken.None);

        result.IsSuccess.Should().BeFalse();
        result.Errors.Should().ContainSingle(e => e.Field == "date" && e.Message == string.Format(HolidayMessages.ClashFormat, "Deepavali"));
        _unitOfWork.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task A_branch_of_another_company_is_refused()
    {
        var elsewhere = Branch.Create(99, "Elsewhere", "ELS", "X");
        _branches.Setup(b => b.GetByUuidAsync(elsewhere.Uuid, It.IsAny<CancellationToken>())).ReturnsAsync(elsewhere);

        var result = await Handler().Handle(new CreateHolidayCommand("Pongal", new DateOnly(2027, 1, 15), HolidayType.Optional, elsewhere.Uuid, null),
            CancellationToken.None);

        result.Errors.Should().ContainSingle(e => e.Field == "BranchId");
        _added.Should().BeEmpty();
    }

    [Fact]
    public async Task A_holiday_of_another_company_is_not_found()
    {
        var other = Holiday.Create(99, "Other", new DateOnly(2026, 12, 25));
        _holidays.Setup(h => h.GetDetailAsync(other.Uuid, It.IsAny<CancellationToken>())).ReturnsAsync(other);
        _holidays.Setup(h => h.GetByUuidAsync(other.Uuid, It.IsAny<CancellationToken>())).ReturnsAsync(other);

        (await Handler().Handle(new UpdateHolidayCommand(other.Uuid, "X", new DateOnly(2026, 12, 25), HolidayType.Public, null, null), CancellationToken.None))
            .Message.Should().Be(HolidayMessages.NotFound);
        (await Handler().Handle(new DeleteHolidayCommand(other.Uuid), CancellationToken.None)).Message.Should().Be(HolidayMessages.NotFound);
        _holidays.Verify(h => h.Remove(It.IsAny<Holiday>()), Times.Never);
    }

    [Fact]
    public async Task An_import_adds_what_fits_and_lists_what_it_skipped()
    {
        var newYear = new DateOnly(2027, 1, 1);
        Clash(newYear, "New Year");
        var holi = new HolidayRequest("Holi", new DateOnly(2027, 3, 22), HolidayType.Public, null, null);

        var result = (await Handler().Handle(new ImportHolidaysCommand([
            new HolidayRequest("New Year's Day", newYear, HolidayType.Public, null, null), holi, holi with { Name = "Holi again" }
        ]), CancellationToken.None)).Data!;

        result.Added.Should().Be(1);
        result.Skipped.Select(s => s.Name).Should().Equal("New Year's Day", "Holi again");
        result.Skipped[1].Reason.Should().Be(HolidayMessages.ClashInImport);
        _added.Select(h => h.Name).Should().Equal("Holi");
    }

    [Fact]
    public async Task Weekly_days_off_are_stored_in_the_form_leave_reads()
    {
        SystemSetting? stored = null;
        _settings.Setup(s => s.GetFirstOrDefaultAsync(It.IsAny<Expression<Func<SystemSetting, bool>>>(), It.IsAny<CancellationToken>())).ReturnsAsync((SystemSetting?)null);
        _settings.Setup(s => s.AddAsync(It.IsAny<SystemSetting>(), It.IsAny<CancellationToken>()))
            .Callback<SystemSetting, CancellationToken>((s, _) => stored = s).ReturnsAsync((SystemSetting s, CancellationToken _) => s);

        var result = (await Handler().Handle(new UpdateWeeklyOffCommand([DayOfWeek.Sunday], true), CancellationToken.None)).Data!;

        stored!.Value.Should().Be("Sunday,AlternateSaturday");
        stored.CompanyId.Should().Be(Company);
        result.Should().BeEquivalentTo(new WeeklyOffDto([DayOfWeek.Sunday], true));
    }
}
