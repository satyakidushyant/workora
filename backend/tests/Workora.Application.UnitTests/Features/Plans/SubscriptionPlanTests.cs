using FluentAssertions;
using Moq;
using Workora.Application.Common.Interfaces;
using Workora.Application.Features.SuperAdmin.Commands;
using Workora.Application.Features.SuperAdmin.Handlers;
using Workora.Application.Features.SuperAdmin.Validators;
using Workora.Domain.Entities;
using Workora.Domain.Enums;
using Workora.Domain.Interfaces;
using Workora.Shared.Constants.Messages;
using Xunit;

namespace Workora.Application.UnitTests.Features.Plans;

/// <summary>Creating, changing and deactivating subscription plans (FR-01.1, FR-01.2).</summary>
public class SubscriptionPlanTests
{
    private readonly Mock<ISubscriptionRepository> _subscriptions = new();
    private readonly Mock<ITenantSnapshotProvider> _snapshots = new();
    private readonly Mock<IUnitOfWork> _unitOfWork = new();
    private readonly SubscriptionPlan _plan;
    private static readonly Guid PlanUuid = Guid.Parse("7a0f3c52-1111-4c2e-9d1a-0000000000a7");

    public SubscriptionPlanTests()
    {
        _plan = SubscriptionPlan.Create("Starter", "Small teams", 999, 25, SubscriptionBillingCycle.Monthly, "STARTER");
        _plan.Id = 7;
        _plan.Uuid = PlanUuid;
        _subscriptions.Setup(s => s.GetPlanWithModulesAsync(PlanUuid, It.IsAny<CancellationToken>())).ReturnsAsync(_plan);
        _subscriptions.Setup(s => s.GetTenantUuidsOnPlanAsync(It.IsAny<int>(), It.IsAny<CancellationToken>())).ReturnsAsync(Array.Empty<Guid>());
    }

    private UpdateSubscriptionPlanCommandHandler Handler() => new(_subscriptions.Object, _snapshots.Object, _unitOfWork.Object);

    private static UpdateSubscriptionPlanCommand Update(bool isActive = true, List<string>? modules = null) =>
        new(PlanUuid, "Starter", "Small teams", 999, 25, SubscriptionBillingCycle.Monthly, isActive, 1, 14, true, modules);

    private static CreateSubscriptionPlanCommand Create(string? code = "GROWTH", List<string>? modules = null, int maxCompanies = 1, int trialDays = 14) =>
        new("Growth", "Growing teams", 2999, 100, SubscriptionBillingCycle.Monthly, code, maxCompanies, trialDays, true, modules);

    [Fact]
    public async Task Handle_GivenTheOnlyActivePlan_RefusesToDeactivateIt()
    {
        _subscriptions.Setup(s => s.AnyOtherActivePlanAsync(7, It.IsAny<CancellationToken>())).ReturnsAsync(false);

        var result = await Handler().Handle(Update(isActive: false), CancellationToken.None);

        result.IsSuccess.Should().BeFalse();
        result.Message.Should().Be(PlatformMessages.LastActivePlan);
        _plan.IsActive.Should().BeTrue();
        _unitOfWork.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Handle_GivenAnotherActivePlan_DeactivatesThePlan()
    {
        _subscriptions.Setup(s => s.AnyOtherActivePlanAsync(7, It.IsAny<CancellationToken>())).ReturnsAsync(true);

        var result = await Handler().Handle(Update(isActive: false), CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        _plan.IsActive.Should().BeFalse();
    }

    [Fact]
    public async Task Handle_GivenModules_KeepsTheCoreModulesAndAddsTheChosenOnes()
    {
        var result = await Handler().Handle(Update(modules: new List<string> { "payroll" }), CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        result.Data!.Modules.Should().Contain("PAYROLL").And.Contain("EMPLOYEE");
    }

    [Fact]
    public void Validate_GivenAnUnknownModule_FailsWithItsName()
    {
        var result = new CreateSubscriptionPlanCommandValidator().Validate(Create(modules: new List<string> { "PAYROLL", "TELEPORT" }));

        result.Errors.Should().ContainSingle(e => e.ErrorMessage == string.Format(PlatformMessages.PlanUnknownModuleFormat, "TELEPORT"));
    }

    [Theory]
    [InlineData("has space")]
    [InlineData("ÜBER")]
    [InlineData("ABCDEFGHIJKLMNOPQRSTUVWXYZ123456")]
    public void Validate_GivenABadCode_Fails(string code)
    {
        new CreateSubscriptionPlanCommandValidator().Validate(Create(code)).Errors
            .Should().Contain(e => e.ErrorMessage == PlatformMessages.PlanCodeInvalid);
    }

    [Theory]
    [InlineData(0, 14, PlatformMessages.PlanMaxCompaniesRange)]
    [InlineData(1, 366, PlatformMessages.PlanTrialDaysRange)]
    [InlineData(1, -1, PlatformMessages.PlanTrialDaysRange)]
    public void Validate_GivenLimitsOutOfRange_Fails(int maxCompanies, int trialDays, string message)
    {
        new CreateSubscriptionPlanCommandValidator().Validate(Create(maxCompanies: maxCompanies, trialDays: trialDays)).Errors
            .Should().Contain(e => e.ErrorMessage == message);
    }

    [Fact]
    public void Validate_GivenAGoodPlan_Passes()
    {
        new CreateSubscriptionPlanCommandValidator().Validate(Create(modules: new List<string> { "payroll", "LEAVE_MGMT" })).IsValid.Should().BeTrue();
        new UpdateSubscriptionPlanCommandValidator().Validate(Update(modules: new List<string> { "ASSETS" })).IsValid.Should().BeTrue();
    }

    [Fact]
    public void Validate_GivenAnUnknownBillingCycle_Fails()
    {
        var command = Update() with { BillingCycle = (SubscriptionBillingCycle)9 };

        new UpdateSubscriptionPlanCommandValidator().Validate(command).Errors
            .Should().Contain(e => e.ErrorMessage == PlatformMessages.PlanBillingCycleInvalid);
    }
}
