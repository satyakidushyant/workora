using System.Linq.Expressions;
using FluentAssertions;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using Workora.Application.Common.Exceptions;
using Workora.Application.Common.Interfaces;
using Workora.Application.Common.Tenancy;
using Workora.Application.Features.SuperAdmin.Handlers;
using Workora.Application.Features.SuperAdmin.Queries;
using Workora.Application.Features.Tenancy.Commands;
using Workora.Application.Features.Tenancy.DTOs;
using Workora.Application.Features.Tenancy.Handlers;
using Workora.Application.Features.Tenancy.Queries;
using Workora.Domain.Entities;
using Workora.Domain.Interfaces;
using Workora.Shared.Constants.Errors;
using Workora.Shared.Constants.Messages;
using Xunit;

namespace Workora.Application.UnitTests.Features.Organizations;

/// <summary>A cancelled organization: its closing dates, data download and purge (FR-02.9).</summary>
public class ClosedOrganizationTests
{
    private static readonly DateTimeOffset CancelledOn = new(2027, 1, 10, 9, 0, 0, TimeSpan.Zero);

    private readonly Mock<IGenericRepository<Tenant>> _tenants = new();
    private readonly Mock<ITenantDataExporter> _exporter = new();
    private readonly Mock<ITenantDataPurger> _purger = new();
    private readonly Mock<ITenantSubscriptionReader> _reader = new();
    private readonly Tenant _tenant = Tenant.Create("ACME", "Acme", "owner@acme.test");

    public ClosedOrganizationTests()
    {
        _tenant.Id = 4;
        _tenants.Setup(t => t.GetFirstOrDefaultAsync(It.IsAny<Expression<Func<Tenant, bool>>>(), It.IsAny<CancellationToken>())).ReturnsAsync(_tenant);
        _reader.Setup(r => r.ReadAsync(4, It.IsAny<CancellationToken>())).ReturnsAsync(new TenantSubscriptionDto());
        _purger.Setup(p => p.PurgeAsync(4, It.IsAny<CancellationToken>())).ReturnsAsync(new Dictionary<string, int> { ["employees"] = 3 });
    }

    private TenantDataRequestsHandler Data() => new(Mock.Of<ITenantContext>(), _tenants.Object, _exporter.Object, _purger.Object,
        NullLogger<TenantDataRequestsHandler>.Instance);

    private TenantAdministrationHandler Admin() => new(_tenants.Object, Mock.Of<ISubscriptionRepository>(), Mock.Of<IUserRepository>(),
        Mock.Of<ITenantSnapshotProvider>(), _reader.Object, Mock.Of<ITenantLifecycleRunner>(), Mock.Of<IUnitOfWork>());

    [Fact]
    public async Task Profile_GivenACancelledOrganization_ShowsWhenItsDataWillBeDeleted()
    {
        _tenant.Cancel(CancelledOn);

        var profile = (await Admin().Handle(new GetTenantDetailsQuery(_tenant.Uuid), CancellationToken.None)).Data!;

        profile.CancelledAt.Should().Be(CancelledOn);
        profile.PurgeDueAt.Should().Be(CancelledOn.AddDays(Tenant.PurgeAfterDays));
        profile.DataPurgedAt.Should().BeNull();
    }

    [Fact]
    public async Task Profile_GivenAnActiveOrganization_HasNoClosingDates()
    {
        var profile = (await Admin().Handle(new GetTenantDetailsQuery(_tenant.Uuid), CancellationToken.None)).Data!;

        profile.CancelledAt.Should().BeNull();
        profile.PurgeDueAt.Should().BeNull();
    }

    [Fact]
    public async Task Purge_GivenTheWrongCode_KeepsTheData()
    {
        _tenant.Cancel(CancelledOn);

        var result = await Data().Handle(new PurgeTenantDataCommand(_tenant.Uuid, "ACMEX"), CancellationToken.None);

        result.IsSuccess.Should().BeFalse();
        result.Message.Should().Be(TenancyMessages.ConfirmationCodeDoesNotMatchOrganization);
        _purger.Verify(p => p.PurgeAsync(It.IsAny<int>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Purge_GivenAnOrganizationThatIsNotCancelled_KeepsTheData()
    {
        var result = await Data().Handle(new PurgeTenantDataCommand(_tenant.Uuid, "ACME"), CancellationToken.None);

        result.IsSuccess.Should().BeFalse();
        _purger.Verify(p => p.PurgeAsync(It.IsAny<int>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Purge_GivenTheCodeInAnyCase_DeletesTheData()
    {
        _tenant.Cancel(CancelledOn);

        var result = await Data().Handle(new PurgeTenantDataCommand(_tenant.Uuid, " acme "), CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        result.Data!["employees"].Should().Be(3);
    }

    [Fact]
    public async Task Export_GivenPurgedData_IsRefused()
    {
        _tenant.Cancel(CancelledOn);
        _tenant.MarkPurged(CancelledOn.AddDays(1));

        var act = () => Data().Handle(new ExportTenantDataQuery(_tenant.Uuid), CancellationToken.None);

        (await act.Should().ThrowAsync<TenantAccessException>()).Which.ErrorCode.Should().Be(TenancyErrorCodes.TenantDataPurged);
        _exporter.Verify(e => e.ExportAsync(It.IsAny<int>(), It.IsAny<Stream>(), It.IsAny<CancellationToken>()), Times.Never);
    }
}
