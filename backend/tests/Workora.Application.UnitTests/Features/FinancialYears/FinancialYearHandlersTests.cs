using FluentAssertions;
using Moq;
using Xunit;
using static Workora.Application.UnitTests.Features.FinancialYears.FinancialYearRulesTests;
using Workora.Application.Common.Interfaces;
using Workora.Application.Features.FinancialYears.Commands;
using Workora.Application.Features.FinancialYears.Handlers;
using Workora.Application.Features.FinancialYears.Queries;
using Workora.Application.UnitTests.Common;
using Workora.Domain.Entities;
using Workora.Domain.Enums;
using Workora.Domain.Interfaces;
using Workora.Shared.Constants.Authorization;
using Workora.Shared.Constants.Messages;

namespace Workora.Application.UnitTests.Features.FinancialYears;

public class FinancialYearHandlersTests
{
    private const int Company = 3;
    private readonly Mock<IFinancialYearRepository> _years = new();
    private readonly Mock<ICompanyRepository> _companies = new();
    private readonly Mock<IUnitOfWork> _unitOfWork = new();
    private readonly Mock<ITenantContext> _tenant = new();
    private readonly Mock<ICurrentUserService> _user = new();
    private readonly Mock<IDateTimeProvider> _clock = new();
    private readonly List<FinancialYear> _stored = new();
    private readonly List<bool[]> _savedCurrents = new();

    public FinancialYearHandlersTests()
    {
        _tenant.Setup(t => t.HasTenant).Returns(true);
        _tenant.Setup(t => t.CompanyId).Returns(Company);
        _tenant.Setup(t => t.AllowedCompanyIds).Returns(new[] { Company });
        _user.Setup(u => u.HasPermission(PolicyNames.FinancialYears.Manage)).Returns(true);
        _clock.Setup(c => c.UtcNow).Returns(new DateTimeOffset(2026, 12, 4, 6, 0, 0, TimeSpan.Zero));
        _years.Setup(y => y.GetForCompanyAsync(Company, It.IsAny<CancellationToken>())).ReturnsAsync(() => _stored.ToList());
        _years.Setup(y => y.AddAsync(It.IsAny<FinancialYear>(), It.IsAny<CancellationToken>()))
            .Callback<FinancialYear, CancellationToken>((y, _) => _stored.Add(y)).ReturnsAsync((FinancialYear y, CancellationToken _) => y);
        // Records which years are current at each save, to prove two are never current at once.
        _unitOfWork.Setup(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()))
            .Callback(() => _savedCurrents.Add(_stored.Select(y => y.IsCurrent).ToArray())).ReturnsAsync(1);
    }

    private FinancialYearHandlers Handler() => new(_years.Object, _companies.Object, _unitOfWork.Object, _tenant.Object, _user.Object, _clock.Object, Payroll());

    private static IPayrollRepository Payroll()
    {
        var payroll = new Mock<IPayrollRepository>();
        payroll.Setup(p => p.GetPagedRunsAsync(It.IsAny<int>(), It.IsAny<int>(), It.IsAny<int?>(), It.IsAny<PayrollStatus?>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<PayrollRun>());
        return payroll.Object;
    }

    [Fact]
    public async Task The_first_year_becomes_current_with_the_usual_name()
    {
        var result = await Handler().Handle(new CreateFinancialYearCommand(" ", new DateOnly(2026, 4, 1), new DateOnly(2027, 3, 31)), default);

        result.IsSuccess.Should().BeTrue();
        result.Data!.Name.Should().Be("FY 2026-27");
        result.Data.IsCurrent.Should().BeTrue();
        _stored.Single().CompanyId.Should().Be(Company);
    }

    [Fact]
    public async Task Overlapping_or_same_name_years_are_refused()
    {
        _stored.Add(Year(1, 2026, current: true));

        var overlap = await Handler().Handle(new CreateFinancialYearCommand(null, new DateOnly(2027, 1, 1), new DateOnly(2027, 12, 31)), default);
        overlap.Message.Should().Be(string.Format(FinancialYearMessages.OverlapFormat, "FY 2026-27"));
        overlap.Errors!.Single().Field.Should().Be("startDate");

        var name = await Handler().Handle(new CreateFinancialYearCommand("fy 2026-27", new DateOnly(2027, 4, 1), new DateOnly(2028, 3, 31)), default);
        name.Message.Should().Be(string.Format(FinancialYearMessages.NameTakenFormat, "FY 2026-27"));
        _stored.Should().ContainSingle();
    }

    [Fact]
    public async Task Making_a_year_current_never_leaves_two_current()
    {
        _stored.Add(Year(1, 2026, current: true));
        _stored.Add(Year(2, 2027));

        var result = await Handler().Handle(new MakeFinancialYearCurrentCommand(FakeEntityIdResolver.Uuid(2)), default);

        result.IsSuccess.Should().BeTrue();
        _stored.Select(y => y.IsCurrent).Should().Equal(false, true);
        _savedCurrents.Should().OnlyContain(s => s.Count(c => c) <= 1);
    }

    [Fact]
    public async Task Closing_the_current_year_hands_over_to_the_next()
    {
        _stored.Add(Year(1, 2025, current: true));
        _stored.Add(Year(2, 2026));

        var result = await Handler().Handle(new CloseFinancialYearCommand(FakeEntityIdResolver.Uuid(1)), default);

        result.IsSuccess.Should().BeTrue();
        result.Data!.IsClosed.Should().BeTrue();
        _stored[1].IsCurrent.Should().BeTrue();
        _savedCurrents.Should().OnlyContain(s => s.Count(c => c) <= 1);
    }

    [Fact]
    public async Task A_closed_year_cannot_be_changed_until_reopened()
    {
        _stored.Add(Year(1, 2024, closed: true));
        _stored.Add(Year(2, 2026, current: true));

        (await Handler().Handle(new UpdateFinancialYearCommand(FakeEntityIdResolver.Uuid(1), "Old", new DateOnly(2024, 4, 1), new DateOnly(2025, 3, 31)), default))
            .Message.Should().Be(FinancialYearMessages.IsClosed);
        (await Handler().Handle(new ReopenFinancialYearCommand(FakeEntityIdResolver.Uuid(1)), default)).IsSuccess.Should().BeTrue();
        (await Handler().Handle(new UpdateFinancialYearCommand(FakeEntityIdResolver.Uuid(1), "Old", new DateOnly(2024, 4, 1), new DateOnly(2025, 3, 31)), default))
            .Data!.Name.Should().Be("Old");
    }

    [Fact]
    public async Task Another_companys_year_is_not_found()
    {
        _stored.Add(Year(1, 2026, current: true));

        (await Handler().Handle(new CloseFinancialYearCommand(FakeEntityIdResolver.Uuid(99)), default)).Message.Should().Be(FinancialYearMessages.NotFound);
        (await Handler().Handle(new DeleteFinancialYearCommand(FakeEntityIdResolver.Uuid(99)), default)).Message.Should().Be(FinancialYearMessages.NotFound);
    }

    [Fact]
    public async Task The_current_year_cannot_be_removed()
    {
        _stored.Add(Year(1, 2026, current: true));
        _stored.Add(Year(2, 2027));

        (await Handler().Handle(new DeleteFinancialYearCommand(FakeEntityIdResolver.Uuid(1)), default)).Message.Should().Be(FinancialYearMessages.CurrentCannotBeDeleted);
        (await Handler().Handle(new DeleteFinancialYearCommand(FakeEntityIdResolver.Uuid(2)), default)).IsSuccess.Should().BeTrue();
        _years.Verify(y => y.Remove(_stored[1]), Times.Once);
    }

    [Fact]
    public async Task Without_a_company_nothing_is_read()
    {
        _tenant.Setup(t => t.CompanyId).Returns((int?)null);
        _tenant.Setup(t => t.AllowedCompanyIds).Returns(Array.Empty<int>());

        (await Handler().Handle(new GetFinancialYearsQuery(), default)).Message.Should().Be(FinancialYearMessages.NoCompany);
        _years.Verify(y => y.GetForCompanyAsync(It.IsAny<int>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task The_list_suggests_the_next_year_and_hides_actions_without_manage()
    {
        _user.Setup(u => u.HasPermission(PolicyNames.FinancialYears.Manage)).Returns(false);
        _stored.Add(Year(1, 2026, current: true));

        var result = await Handler().Handle(new GetFinancialYearsQuery(), default);

        result.Data!.Suggested.Name.Should().Be("FY 2027-28");
        result.Data.Current!.Id.Should().Be(FakeEntityIdResolver.Uuid(1));
        result.Data.CanManage.Should().BeFalse();
        result.Data.Items.Single().Actions.CanEdit.Should().BeFalse();
        result.Data.Items.Single().ContainsToday.Should().BeTrue();
    }
}
