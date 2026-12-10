using System.Linq.Expressions;
using FluentAssertions;
using Moq;
using Workora.Application.Common.Interfaces;
using Workora.Application.Common.Tenancy;
using Workora.Application.Features.SuperAdmin.Commands;
using Workora.Application.Features.SuperAdmin.Handlers;
using Workora.Application.Features.SuperAdmin.Validators;
using Workora.Application.Features.Tenancy.DTOs;
using Workora.Domain.Entities;
using Workora.Domain.Enums;
using Workora.Domain.Interfaces;
using Workora.Shared.Constants.Messages;
using Xunit;

namespace Workora.Application.UnitTests.Features.Organizations;

/// <summary>A SuperAdmin changes an organization's profile, and gives a reason to suspend or cancel it (FR-02.4).</summary>
public class OrganizationProfileTests
{
    private readonly Mock<IGenericRepository<Tenant>> _tenants = new();
    private readonly Mock<ITenantSnapshotProvider> _snapshots = new();
    private readonly Mock<ITenantSubscriptionReader> _reader = new();
    private readonly Mock<IUnitOfWork> _unitOfWork = new();
    private readonly Tenant _tenant = Tenant.Create("ACME", "Acme", "owner@acme.test", "98200 00000", "Acme Pvt Ltd");

    public OrganizationProfileTests()
    {
        _tenant.Id = 4;
        _tenants.Setup(t => t.GetFirstOrDefaultAsync(It.IsAny<Expression<Func<Tenant, bool>>>(), It.IsAny<CancellationToken>())).ReturnsAsync(_tenant);
        _reader.Setup(r => r.ReadAsync(4, It.IsAny<CancellationToken>())).ReturnsAsync(new TenantSubscriptionDto());
    }

    private TenantAdministrationHandler Handler() => new(_tenants.Object, Mock.Of<ISubscriptionRepository>(), Mock.Of<IUserRepository>(),
        _snapshots.Object, _reader.Object, Mock.Of<ITenantLifecycleRunner>(), _unitOfWork.Object);

    private UpdateOrganizationProfileCommand Command(string country = "ae", string zone = "Asia/Dubai", string? phone = " ", string? legal = "Acme FZ LLC") =>
        new(_tenant.Uuid, "Acme Gulf", legal, "office@acme.test", phone, country, zone);

    [Fact]
    public async Task Handle_GivenANewProfile_SavesItAndClearsTheCache()
    {
        var result = await Handler().Handle(Command(), CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        result.Data!.Name.Should().Be("Acme Gulf");
        result.Data.LegalName.Should().Be("Acme FZ LLC");
        result.Data.PrimaryEmail.Should().Be("office@acme.test");
        result.Data.Phone.Should().BeNull();
        result.Data.CountryCode.Should().Be("AE");
        result.Data.TimeZone.Should().Be("Asia/Dubai");
        _unitOfWork.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
        _snapshots.Verify(s => s.InvalidateAsync(_tenant.Uuid, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Handle_GivenAPurgedOrganization_RefusesTheChange()
    {
        _tenant.Cancel();
        _tenant.MarkPurged(DateTimeOffset.UtcNow);

        var result = await Handler().Handle(Command(), CancellationToken.None);

        result.IsSuccess.Should().BeFalse();
        result.Message.Should().Be(PlatformMessages.PurgedOrganizationCannotBeChanged);
        _tenant.Name.Should().Be("Acme");
    }

    [Theory]
    [InlineData("IND", "Asia/Kolkata", PlatformMessages.CountryCodeInvalid)]
    [InlineData("I1", "Asia/Kolkata", PlatformMessages.CountryCodeInvalid)]
    [InlineData("IN", "India Standard Time", PlatformMessages.TimeZoneInvalid)]
    [InlineData("IN", "Mars/Olympus", PlatformMessages.TimeZoneInvalid)]
    public void Validate_GivenABadRegion_Fails(string country, string zone, string message)
    {
        new UpdateOrganizationProfileCommandValidator().Validate(Command(country, zone)).Errors
            .Should().Contain(e => e.ErrorMessage == message);
    }

    [Theory]
    [InlineData("IN", "Asia/Kolkata")]
    [InlineData("us", "America/New_York")]
    [InlineData("GB", "UTC")]
    public void Validate_GivenAGoodProfile_Passes(string country, string zone)
    {
        new UpdateOrganizationProfileCommandValidator().Validate(Command(country, zone)).IsValid.Should().BeTrue();
    }

    [Fact]
    public void Validate_GivenABadEmail_Fails()
    {
        var command = Command() with { PrimaryEmail = "not-an-email" };

        new UpdateOrganizationProfileCommandValidator().Validate(command).Errors
            .Should().Contain(e => e.ErrorMessage == PlatformMessages.PrimaryEmailInvalid);
    }

    [Theory]
    [InlineData(TenantStatusAction.Suspend, null, false)]
    [InlineData(TenantStatusAction.Suspend, "  ok  ", false)]
    [InlineData(TenantStatusAction.Cancel, "", false)]
    [InlineData(TenantStatusAction.Suspend, "Invoice unpaid for 60 days", true)]
    [InlineData(TenantStatusAction.Cancel, "Customer asked to close", true)]
    [InlineData(TenantStatusAction.Reactivate, null, true)]
    public void Validate_StatusChange_NeedsAReasonToSuspendOrCancel(TenantStatusAction action, string? reason, bool valid)
    {
        new ChangeTenantStatusCommandValidator().Validate(new ChangeTenantStatusCommand(Guid.NewGuid(), action, reason)).IsValid.Should().Be(valid);
    }
}
