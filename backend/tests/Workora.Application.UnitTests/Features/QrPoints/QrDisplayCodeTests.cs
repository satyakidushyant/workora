using FluentAssertions;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using Workora.Application.Common.Interfaces;
using Workora.Application.Features.QrPoints.Common;
using Workora.Application.Features.QrPoints.Handlers;
using Workora.Application.Features.QrPoints.Queries;
using Workora.Domain.Entities;
using Workora.Domain.Enums;
using Workora.Domain.Interfaces;
using Workora.Shared.Constants.Authorization;
using Workora.Shared.Constants.Domain;
using Workora.Shared.Constants.Messages;
using Xunit;

namespace Workora.Application.UnitTests.Features.QrPoints;

/// <summary>What a gate screen gets with its display key (FR-17.6).</summary>
public class QrDisplayCodeTests
{
    private const int Company = 3;
    private const int Tenant = 5;
    private static readonly byte[] Key = Enumerable.Range(1, 32).Select(i => (byte)i).ToArray();

    // 12 seconds into a window.
    private static readonly DateTimeOffset Now = new(2027, 3, 2, 3, 30, 12, TimeSpan.Zero);

    private readonly Mock<IQrPointRepository> _points = new();
    private readonly Mock<IQrPointGate> _gate = new();
    private readonly Mock<IQrCodeKeys> _keys = new();
    private readonly Mock<ITenantContext> _tenant = new();
    private readonly Mock<ITenantContextSetter> _scope = new();
    private readonly Mock<ITenantSnapshotProvider> _tenants = new();
    private readonly Mock<IDateTimeProvider> _clock = new();
    private DateTimeOffset _now = Now;

    public QrDisplayCodeTests()
    {
        _clock.Setup(c => c.UtcNow).Returns(() => _now);
        _keys.Setup(k => k.KeyFor(It.IsAny<Guid>(), It.IsAny<int>())).Returns(Key);
    }

    private static QrPoint Point(out string key, bool active = true)
    {
        var (issued, prefix, hash) = QrPointKeys.Issue();
        key = issued;
        var point = QrPoint.Create(Company, null, "Main gate", prefix, hash, Now);
        point.AssignTenant(Tenant);
        point.SetActive(active);
        return point;
    }

    private QrPointQueryHandlers Handlers() => new(_points.Object, _gate.Object, _keys.Object, _tenant.Object, _clock.Object);

    #region Display code

    [Fact]
    public async Task The_screen_gets_the_current_code_with_when_it_changes()
    {
        var point = Point(out var key);
        _gate.Setup(g => g.OpenAsync(key, It.IsAny<CancellationToken>())).ReturnsAsync((point, "Acme India", (string?)null));

        var result = await Handlers().Handle(new GetQrDisplayCodeQuery(key), default);

        result.IsSuccess.Should().BeTrue(result.Message);
        var dto = result.Data!;
        dto.PointName.Should().Be("Main gate");
        dto.CompanyName.Should().Be("Acme India");
        dto.BranchName.Should().BeNull();
        dto.ExpiresAt.Should().Be(new DateTimeOffset(2027, 3, 2, 3, 30, 30, TimeSpan.Zero));
        dto.RefreshSeconds.Should().Be(QrPointLimits.DisplayRefreshSeconds, "18 seconds are left, more than the longest wait");

        var parts = QrCodes.Read(dto.Code)!;
        parts.Uuid.Should().Be(point.Uuid);
        parts.Window.Should().Be(QrCodes.WindowOf(Now));
        QrCodes.IsGenuine(parts, Key).Should().BeTrue();
        _keys.Verify(k => k.KeyFor(point.Uuid, point.KeyVersion), Times.Once);
    }

    [Fact]
    public async Task Near_the_end_of_a_window_the_screen_asks_again_when_the_code_changes()
    {
        var point = Point(out var key);
        _gate.Setup(g => g.OpenAsync(key, It.IsAny<CancellationToken>())).ReturnsAsync((point, "Acme India", (string?)null));
        _now = Now.AddSeconds(15.5);

        (await Handlers().Handle(new GetQrDisplayCodeQuery(key), default)).Data!.RefreshSeconds.Should().Be(3);
    }

    [Fact]
    public async Task A_refused_key_gets_the_gates_reason()
    {
        _gate.Setup(g => g.OpenAsync("bad", It.IsAny<CancellationToken>())).ReturnsAsync(((QrPoint?)null, (string?)null, QrPointMessages.KeyInvalid));

        var result = await Handlers().Handle(new GetQrDisplayCodeQuery("bad"), default);

        result.IsSuccess.Should().BeFalse();
        result.Message.Should().Be(QrPointMessages.KeyInvalid);
        result.Data.Should().BeNull();
    }

    #endregion

    #region Gate

    private void Organization(bool attendance = true, bool companyActive = true, TenantStatus status = TenantStatus.Active) =>
        _tenants.Setup(t => t.GetByIdAsync(Tenant, It.IsAny<CancellationToken>())).ReturnsAsync(
            new TenantInfo(Tenant, Guid.NewGuid(), "ACME", "Acme", status, new[] { new TenantCompanyInfo(Company, Guid.NewGuid(), "AC", "Acme India", companyActive) })
            {
                Modules = attendance ? new[] { ModuleCodes.Attendance } : Array.Empty<string>()
            });

    private Task<(QrPoint? Point, string? CompanyName, string? Error)> Open(string? key) =>
        new QrPointGate(_points.Object, _scope.Object, _tenants.Object, _clock.Object, NullLogger<QrPointGate>.Instance).OpenAsync(key);

    [Fact]
    public async Task A_good_display_key_scopes_the_request_to_its_company()
    {
        var point = Point(out var key);
        _points.Setup(p => p.GetByKeyPrefixAsync(point.KeyPrefix, It.IsAny<CancellationToken>())).ReturnsAsync(point);
        Organization();

        var (opened, company, error) = await Open(key);

        error.Should().BeNull();
        opened.Should().BeSameAs(point);
        company.Should().Be("Acme India");
        _scope.Verify(s => s.SetSystem(), Times.Once);
        _scope.Verify(s => s.SetTenant(It.Is<TenantContextSnapshot>(t => t.TenantId == Tenant && t.CompanyId == Company
            && t.AllowedCompanyIds.SequenceEqual(new[] { Company }))), Times.Once);
    }

    [Fact]
    public async Task Missing_malformed_and_wrong_display_keys_are_refused()
    {
        var point = Point(out var key);
        _points.Setup(p => p.GetByKeyPrefixAsync(point.KeyPrefix, It.IsAny<CancellationToken>())).ReturnsAsync(point);
        Organization();

        (await Open(null)).Error.Should().Be(QrPointMessages.KeyMissing);
        (await Open("wkd_abcdefgh_secret")).Error.Should().Be(QrPointMessages.KeyInvalid);
        (await Open(key + "x")).Error.Should().Be(QrPointMessages.KeyInvalid);
        _scope.Verify(s => s.SetTenant(It.IsAny<TenantContextSnapshot>()), Times.Never);
    }

    [Fact]
    public async Task An_inactive_point_shows_no_code()
    {
        var point = Point(out var key, active: false);
        _points.Setup(p => p.GetByKeyPrefixAsync(point.KeyPrefix, It.IsAny<CancellationToken>())).ReturnsAsync(point);
        Organization();

        (await Open(key)).Error.Should().Be(QrPointMessages.PointOff);
        _scope.Verify(s => s.SetTenant(It.IsAny<TenantContextSnapshot>()), Times.Never);
    }

    [Theory]
    [InlineData(false, true, TenantStatus.Active)]
    [InlineData(true, false, TenantStatus.Active)]
    [InlineData(true, true, TenantStatus.Suspended)]
    [InlineData(true, true, TenantStatus.Expired)]
    public async Task An_organization_that_is_not_running_gets_no_code(bool attendance, bool companyActive, TenantStatus status)
    {
        var point = Point(out var key);
        _points.Setup(p => p.GetByKeyPrefixAsync(point.KeyPrefix, It.IsAny<CancellationToken>())).ReturnsAsync(point);
        Organization(attendance, companyActive, status);

        (await Open(key)).Error.Should().Be(QrPointMessages.OrganizationUnavailable);
        _scope.Verify(s => s.SetTenant(It.IsAny<TenantContextSnapshot>()), Times.Never);
    }

    #endregion

    #region Point

    [Fact]
    public void A_new_link_moves_to_a_new_code_key_version()
    {
        var point = Point(out _);
        var version = point.KeyVersion;

        point.RenewLink("hgfedcba", new string('1', 64), Now);

        point.KeyVersion.Should().Be(version + 1);
        point.KeyPrefix.Should().Be("hgfedcba");
    }

    [Theory]
    [InlineData("")]
    [InlineData(" A ")]
    public void A_point_name_must_have_two_to_a_hundred_characters(string name)
    {
        var act = () => QrPoint.Create(Company, null, name, "abcdefgh", new string('0', 64), Now);

        act.Should().Throw<Workora.Domain.Exceptions.DomainException>();
        FluentActions.Invoking(() => QrPoint.Create(Company, null, new string('a', QrPointLimits.NameMaxLength + 1), "abcdefgh", new string('0', 64), Now))
            .Should().Throw<Workora.Domain.Exceptions.DomainException>();
    }

    #endregion
}
