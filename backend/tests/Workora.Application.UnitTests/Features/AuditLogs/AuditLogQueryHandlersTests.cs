using FluentAssertions;
using Moq;
using Xunit;
using Workora.Application.Common.Interfaces;
using Workora.Application.Features.AuditLogs.Handlers;
using Workora.Application.Features.AuditLogs.Queries;
using Workora.Application.Features.AuditLogs.Validators;
using Workora.Application.UnitTests.Common;
using Workora.Domain.Entities;
using Workora.Domain.Interfaces;
using Workora.Shared.Constants.Domain;
using Workora.Shared.Constants.Messages;

namespace Workora.Application.UnitTests.Features.AuditLogs;

public class AuditLogQueryHandlersTests
{
    private const int Tenant = 7;
    private const int Company = 3;
    private readonly Mock<IAuditLogRepository> _logs = new();
    private readonly Mock<ITenantContext> _tenant = new();
    private readonly Mock<IDateTimeProvider> _clock = new();

    public AuditLogQueryHandlersTests()
    {
        _tenant.Setup(t => t.HasTenant).Returns(true);
        _tenant.Setup(t => t.TenantId).Returns(Tenant);
        _tenant.Setup(t => t.CompanyId).Returns(Company);
        _clock.Setup(c => c.UtcNow).Returns(new DateTimeOffset(2026, 4, 1, 20, 0, 0, TimeSpan.Zero));
    }

    private AuditLogQueryHandlers Handler() => new(_logs.Object, _tenant.Object, _clock.Object, new FakeEntityIdResolver());

    private static AuditLog Entry(string action = AuditLimits.Updated) =>
        AuditLog.Create(action, "Employee", "12", 4, "hr@acme.test", "{\"City\":\"Pune\"}", "{\"City\":\"Mumbai\"}", "10.0.0.1", "tests", Company);

    [Fact]
    public async Task List_reads_only_the_current_organization_with_India_days()
    {
        AuditLogFilter? seen = null;
        _logs.Setup(l => l.GetPagedAsync(Tenant, It.IsAny<AuditLogFilter>(), 2, 10, It.IsAny<CancellationToken>()))
            .Callback<int, AuditLogFilter, int, int, CancellationToken>((_, f, _, _, _) => seen = f)
            .ReturnsAsync((new[] { Entry() }, 11));

        var result = await Handler().Handle(new GetAuditLogsQuery(new DateOnly(2026, 4, 1), new DateOnly(2026, 4, 1), " Employee ", SearchTerm: "  ",
            CurrentCompanyOnly: true, PageNumber: 2, PageSize: 10), default);

        result.IsSuccess.Should().BeTrue();
        result.Data!.TotalCount.Should().Be(11);
        result.Data.Items.Single().Changes.Single().Should().Be(new Workora.Application.Common.Auditing.AuditChange("City", "Pune", "Mumbai"));
        result.Data.Items.Single().CompanyId.Should().Be(FakeEntityIdResolver.Uuid(Company), "only the company uuid leaves the API");
        seen!.From.Should().Be(new DateTimeOffset(2026, 3, 31, 18, 30, 0, TimeSpan.Zero));
        seen.To.Should().Be(new DateTimeOffset(2026, 4, 1, 18, 30, 0, TimeSpan.Zero));
        seen.From!.Value.Offset.Should().Be(TimeSpan.Zero);
        seen.EntityName.Should().Be("Employee");
        seen.Search.Should().BeNull();
        seen.CompanyId.Should().Be(Company);
    }

    [Fact]
    public async Task Without_an_organization_nothing_is_read()
    {
        _tenant.Setup(t => t.HasTenant).Returns(false);

        (await Handler().Handle(new GetAuditLogsQuery(), default)).Message.Should().Be(AuditLogMessages.NoTenant);
        (await Handler().Handle(new GetSignInsQuery(), default)).IsSuccess.Should().BeFalse();
        (await Handler().Handle(new GetAuditLogQuery(1), default)).IsSuccess.Should().BeFalse();
        _logs.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task Another_organizations_entry_is_not_found()
    {
        _logs.Setup(l => l.GetAsync(Tenant, 5, It.IsAny<CancellationToken>())).ReturnsAsync((AuditLog?)null);

        (await Handler().Handle(new GetAuditLogQuery(5), default)).Message.Should().Be(AuditLogMessages.NotFound);
    }

    [Fact]
    public async Task Export_refuses_more_than_the_limit()
    {
        _logs.Setup(l => l.GetForExportAsync(Tenant, It.IsAny<AuditLogFilter>(), AuditLimits.MaxExportRows, It.IsAny<CancellationToken>()))
            .ReturnsAsync((Array.Empty<AuditLog>(), AuditLimits.MaxExportRows + 1));

        (await Handler().Handle(new ExportAuditLogsQuery(), default)).Message.Should().Be(AuditLogMessages.ExportTooLarge);
    }

    [Fact]
    public async Task Export_makes_an_excel_file()
    {
        _logs.Setup(l => l.GetForExportAsync(Tenant, It.IsAny<AuditLogFilter>(), AuditLimits.MaxExportRows, It.IsAny<CancellationToken>()))
            .ReturnsAsync((new[] { Entry(), Entry(AuditLimits.Created) }, 2));

        var result = await Handler().Handle(new ExportAuditLogsQuery(), default);

        result.IsSuccess.Should().BeTrue();
        result.Data!.FileName.Should().Be("audit-log-2026-04-02.xlsx");
        result.Data.Content.Length.Should().BeGreaterThan(0);
    }

    [Fact]
    public async Task Record_history_reads_that_record_only()
    {
        _logs.Setup(l => l.GetPagedAsync(Tenant, It.Is<AuditLogFilter>(f => f.EntityName == "Employee" && f.EntityId == "12" && f.CompanyId == null), 1, 200,
            It.IsAny<CancellationToken>())).ReturnsAsync((new[] { Entry() }, 1));

        (await Handler().Handle(new GetRecordHistoryQuery("Employee", "12"), default)).Data.Should().ContainSingle();
    }

    [Fact]
    public async Task Sign_ins_report_the_failed_count()
    {
        _logs.Setup(l => l.GetSignInsPagedAsync(Tenant, null, null, false, "acme", 1, 25, It.IsAny<CancellationToken>()))
            .ReturnsAsync((new[] { LoginAuditLog.Create("a@acme.test", false, "10.0.0.1", "tests", AuditLimits.SignInWrongPassword, 4) }, 1, 1));

        var result = await Handler().Handle(new GetSignInsQuery(Success: false, SearchTerm: "acme"), default);

        result.Data!.Failed.Should().Be(1);
        result.Data.Items.Single().Details.Should().Be(AuditLimits.SignInWrongPassword);
    }

    [Fact]
    public void Validators_reject_bad_ranges_and_pages()
    {
        new GetAuditLogsQueryValidator().Validate(new GetAuditLogsQuery(new DateOnly(2026, 4, 2), new DateOnly(2026, 4, 1))).IsValid.Should().BeFalse();
        new GetAuditLogsQueryValidator().Validate(new GetAuditLogsQuery(PageSize: AuditLimits.MaxPageSize + 1)).IsValid.Should().BeFalse();
        new GetAuditLogsQueryValidator().Validate(new GetAuditLogsQuery(SearchTerm: new string('a', AuditLimits.MaxSearchLength + 1))).IsValid.Should().BeFalse();
        new GetAuditLogsQueryValidator().Validate(new GetAuditLogsQuery(new DateOnly(2026, 4, 1), new DateOnly(2026, 4, 1))).IsValid.Should().BeTrue();
        new GetRecordHistoryQueryValidator().Validate(new GetRecordHistoryQuery("Employee", " ")).IsValid.Should().BeFalse();
        new GetSignInsQueryValidator().Validate(new GetSignInsQuery(PageNumber: 0)).IsValid.Should().BeFalse();
        new GetAuditLogQueryValidator().Validate(new GetAuditLogQuery(0)).IsValid.Should().BeFalse();
    }
}
