using FluentAssertions;
using Moq;
using Workora.Application.Common.Interfaces;
using Workora.Application.Common;
using Workora.Application.Features.Assets.Commands;
using Workora.Application.Features.Assets.Handlers;
using Workora.Application.Features.Assets.Queries;
using Workora.Application.Features.Assets.Validators;
using Workora.Application.UnitTests.Common;
using Workora.Domain.Entities;
using Workora.Domain.Enums;
using Workora.Domain.Exceptions;
using Workora.Domain.Interfaces;
using Workora.Shared.Constants.Messages;

namespace Workora.Application.UnitTests.Features.Assets;

public class AssetRepairTests
{
    private const int Company = 5;
    private static readonly DateTimeOffset Now = new(2026, 6, 15, 6, 0, 0, TimeSpan.Zero);
    private static readonly DateOnly Today = new(2026, 6, 15);

    private readonly Mock<IAssetRepository> _assets = new();
    private readonly Mock<IEmployeeRepository> _employees = new();
    private readonly Mock<ISelfServiceEmployeeResolver> _self = new();
    private readonly Mock<ITenantContext> _tenant = new();
    private readonly Mock<IDateTimeProvider> _clock = new();
    private readonly Mock<IUnitOfWork> _unitOfWork = new();
    private readonly Asset _laptop = Asset.Create(Company, "MacBook Pro", "LAP-001", "Laptop", null, 150000m, new DateOnly(2026, 1, 10), null);

    public AssetRepairTests()
    {
        _tenant.Setup(t => t.HasTenant).Returns(true);
        _tenant.Setup(t => t.CompanyId).Returns(Company);
        _tenant.Setup(t => t.AllowedCompanyIds).Returns(new[] { Company });
        _clock.Setup(c => c.UtcNow).Returns(Now);
        _self.Setup(s => s.CurrentUserIdAsync(It.IsAny<CancellationToken>())).ReturnsAsync(9);
        _assets.Setup(a => a.GetWithAssignmentsAsync(It.IsAny<int>(), It.IsAny<CancellationToken>())).ReturnsAsync(_laptop);
    }

    private AssetCommandHandlers Handlers() =>
        new(_assets.Object, _employees.Object, _self.Object, _tenant.Object, _clock.Object, _unitOfWork.Object, new FakeEntityIdResolver());

    [Fact]
    public void A_repair_is_logged_from_sending_to_coming_back()
    {
        var a = _laptop;
        var r = a.SendToRepair(new DateOnly(2026, 5, 1), "  Battery swells ", "  iCare ", 9);
        a.CurrentRepair.Should().BeSameAs(r);
        r.Issue.Should().Be("Battery swells");
        r.Vendor.Should().Be("iCare");
        r.IsOpen.Should().BeTrue();

        a.BackFromRepair(new DateOnly(2026, 5, 6), null, 4500m, " New battery ", 7);
        a.Status.Should().Be(AssetStatus.Available);
        a.CurrentRepair.Should().BeNull();
        r.ReturnedDate.Should().Be(new DateOnly(2026, 5, 6));
        r.Outcome.Should().Be(AssetRepairOutcome.Fixed);
        r.Vendor.Should().Be("iCare");
        r.Cost.Should().Be(4500m);
        r.ReturnNotes.Should().Be("New battery");
        r.ClosedByUserId.Should().Be(7);

        a.SendToRepair(new DateOnly(2026, 6, 1), "Keyboard", null, 9);
        a.BackFromRepair(new DateOnly(2026, 6, 2), "In-house", 500m, null, 9);
        a.Repairs.Last().Vendor.Should().Be("In-house");
        a.RepairCost.Should().Be(5000m);
        a.LastRepairReturnedDate.Should().Be(new DateOnly(2026, 6, 2));
    }

    [Fact]
    public void Taking_back_for_repair_opens_a_repair_with_the_condition()
    {
        var a = _laptop;
        a.AssignTo(5, new DateOnly(2026, 2, 1), null, 9);
        a.TakeBack(new DateOnly(2026, 3, 1), "Cracked screen", true, 9);
        a.CurrentRepair!.Issue.Should().Be("Cracked screen");
        a.CurrentRepair.SentDate.Should().Be(new DateOnly(2026, 3, 1));

        var b = Asset.Create(Company, "Phone", "PH-1", "Phone", null, null, null, null);
        b.AssignTo(5, new DateOnly(2026, 2, 1), null, 9);
        b.Invoking(x => x.TakeBack(new DateOnly(2026, 3, 1), " ", true, 9)).Should().Throw<DomainException>();
    }

    [Fact]
    public void Retiring_in_repair_writes_the_repair_off()
    {
        var a = _laptop;
        a.SendToRepair(new DateOnly(2026, 5, 1), "Water damage", "iCare", 9);
        a.Retire(new DateOnly(2026, 5, 9), 7);
        a.Status.Should().Be(AssetStatus.Retired);
        var r = a.Repairs.Single();
        r.Outcome.Should().Be(AssetRepairOutcome.WrittenOff);
        r.ReturnedDate.Should().Be(new DateOnly(2026, 5, 9));
        r.Cost.Should().BeNull();
    }

    [Fact]
    public void Coming_back_without_a_logged_repair_still_works()
    {
        var a = _laptop;
        typeof(Asset).GetProperty(nameof(Asset.Status))!.SetValue(a, AssetStatus.InRepair);
        a.BackFromRepair(Today, null, 100m, null, 9);
        a.Status.Should().Be(AssetStatus.Available);
        a.Repairs.Should().BeEmpty();
    }

    [Fact]
    public async Task Sending_checks_the_status_and_the_day()
    {
        var h = Handlers();
        (await h.Handle(new SendAssetToRepairCommand(FakeEntityIdResolver.Uuid(1), Today.AddDays(1), "Fan", null), default))
            .Errors!.Single().Field.Should().Be("sentDate");

        _laptop.AssignTo(5, new DateOnly(2026, 2, 1), null, 9);
        (await h.Handle(new SendAssetToRepairCommand(FakeEntityIdResolver.Uuid(1), Today, "Fan", null), default)).Message.Should().Contain("Take it back first");
        _laptop.TakeBack(new DateOnly(2026, 6, 10), null, false, 9);

        var early = await h.Handle(new SendAssetToRepairCommand(FakeEntityIdResolver.Uuid(1), new DateOnly(2026, 6, 9), "Fan", null), default);
        early.IsSuccess.Should().BeFalse();
        early.Errors!.Single().Field.Should().Be("sentDate");

        var ok = await h.Handle(new SendAssetToRepairCommand(FakeEntityIdResolver.Uuid(1), new DateOnly(2026, 6, 10), "Fan", "iCare"), default);
        ok.IsSuccess.Should().BeTrue();
        ok.Data!.Repairs.Single().Vendor.Should().Be("iCare");
        _unitOfWork.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);

        (await h.Handle(new SendAssetToRepairCommand(FakeEntityIdResolver.Uuid(1), Today, "Again", null), default)).Message.Should().Be(AssetMessages.ThisAssetIsInRepair);
    }

    [Fact]
    public async Task Coming_back_cannot_be_before_it_went()
    {
        var h = Handlers();
        (await h.Handle(new CompleteAssetRepairCommand(FakeEntityIdResolver.Uuid(1), Today, null, null, null), default)).Message.Should().Be(AssetMessages.AssetIsNotInRepair);

        _laptop.SendToRepair(new DateOnly(2026, 6, 10), "Fan", null, 9);
        var early = await h.Handle(new CompleteAssetRepairCommand(FakeEntityIdResolver.Uuid(1), new DateOnly(2026, 6, 9), null, 100m, null), default);
        early.Errors!.Single().Field.Should().Be("returnedDate");

        var ok = await h.Handle(new CompleteAssetRepairCommand(FakeEntityIdResolver.Uuid(1), Today, "iCare", 1200m, "Fan replaced"), default);
        ok.IsSuccess.Should().BeTrue();
        ok.Data!.RepairCost.Should().Be(1200m);
        ok.Data.Asset.Status.Should().Be(AssetStatus.Available);

        var again = await h.Handle(new SendAssetToRepairCommand(FakeEntityIdResolver.Uuid(1), new DateOnly(2026, 6, 14), "Fan", null), default);
        again.Errors!.Single().Field.Should().Be("sentDate");
    }

    [Fact]
    public async Task The_log_counts_open_repairs_and_sums_costs()
    {
        var fixedOne = _laptop.SendToRepair(new DateOnly(2026, 5, 1), "Fan", null, 9);
        _laptop.BackFromRepair(new DateOnly(2026, 5, 2), null, 800m, null, 9);
        var open = _laptop.SendToRepair(new DateOnly(2026, 6, 1), "Screen", null, 9);
        typeof(AssetRepair).GetProperty(nameof(AssetRepair.Asset))!.SetValue(fixedOne, _laptop);
        typeof(AssetRepair).GetProperty(nameof(AssetRepair.Asset))!.SetValue(open, _laptop);
        _assets.Setup(a => a.GetRepairsAsync(Company, false, 2026, It.IsAny<int>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[] { open, fixedOne });

        var log = (await new AssetQueryHandlers(_assets.Object, _self.Object, _tenant.Object, new FakeEntityIdResolver())
            .Handle(new GetAssetRepairsQuery(null, false, 2026), default)).Data!;
        log.OpenCount.Should().Be(1);
        log.TotalCost.Should().Be(800m);
        log.Items.First().AssetTag.Should().Be("LAP-001");
        log.Items.First().Repair.Issue.Should().Be("Screen");
    }

    [Fact]
    public void Validators_need_an_issue_and_a_sane_cost()
    {
        var send = new SendAssetToRepairCommandValidator();
        send.Validate(new SendAssetToRepairCommand(FakeEntityIdResolver.Uuid(1), Today, "  ", null)).IsValid.Should().BeFalse();
        send.Validate(new SendAssetToRepairCommand(FakeEntityIdResolver.Uuid(1), Today, "Fan", new string('x', 151))).IsValid.Should().BeFalse();
        send.Validate(new SendAssetToRepairCommand(FakeEntityIdResolver.Uuid(1), Today, "Fan", null)).IsValid.Should().BeTrue();

        var back = new CompleteAssetRepairCommandValidator();
        back.Validate(new CompleteAssetRepairCommand(FakeEntityIdResolver.Uuid(1), Today, null, -1m, null)).IsValid.Should().BeFalse();
        back.Validate(new CompleteAssetRepairCommand(FakeEntityIdResolver.Uuid(1), Today, null, 100_000_001m, null)).IsValid.Should().BeFalse();
        back.Validate(new CompleteAssetRepairCommand(FakeEntityIdResolver.Uuid(1), Today, null, 0m, null)).IsValid.Should().BeTrue();
        back.Validate(new CompleteAssetRepairCommand(FakeEntityIdResolver.Uuid(1), Today, null, null, null)).IsValid.Should().BeTrue();

        new GetAssetRepairsQueryValidator().Validate(new GetAssetRepairsQuery(null, false, 1999)).IsValid.Should().BeFalse();
    }
}
