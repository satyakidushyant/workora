using System.IO.Compression;
using System.Security.Cryptography;
using System.Text;
using FluentAssertions;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using Workora.Application.Common.Interfaces;
using Workora.Application.Features.AuditLogs.Common;
using Workora.Application.Features.AuditLogs.Handlers;
using Workora.Application.Features.AuditLogs.Queries;
using Workora.Application.Features.AuditLogs.Validators;
using Workora.Application.UnitTests.Common;
using Workora.Domain.Entities;
using Workora.Domain.Interfaces;
using Workora.Shared.Constants.Domain;
using Workora.Shared.Constants.Messages;
using Xunit;

namespace Workora.Application.UnitTests.Features.AuditLogs;

public class AuditRetentionTests
{
    private const int TenantId = 7;
    private static readonly DateTimeOffset Now = new(2026, 12, 7, 6, 0, 0, TimeSpan.Zero);

    [Fact]
    public void The_live_log_keeps_this_India_month_and_the_keep_period_before_it()
    {
        AuditRetention.ArchiveBefore(Now, 24).Should().Be(new DateOnly(2024, 12, 1));
        AuditRetention.ArchiveBefore(new DateTimeOffset(2026, 11, 30, 19, 0, 0, TimeSpan.Zero), 12).Should().Be(new DateOnly(2025, 12, 1));
        AuditRetention.Start(new DateOnly(2024, 10, 1)).Should().Be(new DateTimeOffset(2024, 9, 30, 18, 30, 0, TimeSpan.Zero));
    }

    [Fact]
    public void Due_months_run_from_the_oldest_entry_to_the_keep_period()
    {
        AuditRetention.DueMonths(null, new DateOnly(2024, 12, 1)).Should().BeEmpty();
        AuditRetention.DueMonths(new DateTimeOffset(2024, 9, 30, 19, 0, 0, TimeSpan.Zero), new DateOnly(2024, 12, 1))
            .Should().Equal(new DateOnly(2024, 10, 1), new DateOnly(2024, 11, 1));
        AuditRetention.DueMonths(new DateTimeOffset(2025, 1, 1, 0, 0, 0, TimeSpan.Zero), new DateOnly(2024, 12, 1)).Should().BeEmpty();
        AuditRetention.MonthName(2024, 10).Should().Be("October 2024");
        AuditRetention.MonthKey(2024, 1).Should().Be("2024-01");
    }

    [Fact]
    public void Csv_quotes_cells_and_keeps_spreadsheets_from_running_formulas()
    {
        AuditRetention.Csv(["1", null, "a,b", "say \"hi\"", "two\nlines", "=SUM(A1)", "+1", "-2", "@x", "ok"])
            .Should().Be("1,,\"a,b\",\"say \"\"hi\"\"\",\"two\nlines\",'=SUM(A1),'+1,'-2,'@x,ok");
        AuditRetention.Csv(["=HYPERLINK(\"x\",\"y\")"]).Should().Be("\"'=HYPERLINK(\"\"x\"\",\"\"y\"\")\"");
    }

    [Theory]
    [InlineData(11, false)]
    [InlineData(12, true)]
    [InlineData(96, true)]
    [InlineData(97, false)]
    public void The_keep_period_is_12_to_96_months(int months, bool valid)
    {
        new UpdateAuditRetentionCommandValidator().Validate(new UpdateAuditRetentionCommand(months)).IsValid.Should().Be(valid);
        var tenant = Tenant.Create("ACME", "Acme", "admin@acme.test");
        var set = () => tenant.SetAuditKeepMonths(months);
        if (valid) set.Should().NotThrow(); else set.Should().Throw<ArgumentOutOfRangeException>();
    }

    private sealed class Archiver
    {
        public readonly Mock<IAuditLogRepository> Logs = new();
        public readonly Mock<IAuditArchiveRepository> Archives = new();
        public readonly Mock<IGenericRepository<Tenant>> Tenants = new();
        public readonly Mock<IFileStorageService> Storage = new();
        public readonly Mock<IUnitOfWork> UnitOfWork = new();
        public readonly Mock<ITenantContext> Tenant = new();
        public readonly Mock<IDateTimeProvider> Clock = new();
        public byte[] Uploaded = [];
        public AuditArchive? Saved;

        public Archiver()
        {
            var tenant = Workora.Domain.Entities.Tenant.Create("ACME", "Acme", "admin@acme.test");
            tenant.Id = TenantId;
            Tenant.Setup(t => t.TenantId).Returns(TenantId);
            Tenants.Setup(t => t.GetByIdAsync(TenantId, It.IsAny<CancellationToken>())).ReturnsAsync(tenant);
            Clock.Setup(c => c.UtcNow).Returns(Now);
            Logs.Setup(l => l.GetOldestAsync(TenantId, It.IsAny<CancellationToken>())).ReturnsAsync(new DateTimeOffset(2024, 10, 15, 0, 0, 0, TimeSpan.Zero));
            var october = AuditRetention.Start(new DateOnly(2024, 10, 1));
            Logs.Setup(l => l.CountBetweenAsync(TenantId, It.IsAny<DateTimeOffset>(), It.IsAny<DateTimeOffset>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync((int _, DateTimeOffset from, DateTimeOffset _, CancellationToken _) => from == october ? (2, 1) : (0, 0));
            var first = AuditLog.Create(AuditLimits.Updated, "Employee", "12", 4, "hr@acme.test", "{\"City\":\"Pune\"}", "{\"City\":\"=cmd\"}",
                "10.0.0.1", "tests", 3, at: october.AddDays(2));
            first.Id = 5;
            var second = AuditLog.Create(AuditLimits.Deleted, "Holiday", "8", null, null, null, null, "10.0.0.2", "tests", 3, at: october.AddDays(3));
            second.Id = 9;
            Logs.SetupSequence(l => l.GetEntryBatchAsync(TenantId, october, It.IsAny<DateTimeOffset>(), It.IsAny<int>(), AuditRetention.BatchSize, It.IsAny<CancellationToken>()))
                .ReturnsAsync(new[] { first, second }).ReturnsAsync(Array.Empty<AuditLog>());
            var signIn = LoginAuditLog.Create("hr@acme.test", false, "10.0.0.1", "tests", "Wrong password");
            signIn.Id = 3;
            Logs.SetupSequence(l => l.GetSignInBatchAsync(TenantId, october, It.IsAny<DateTimeOffset>(), It.IsAny<int>(), AuditRetention.BatchSize, It.IsAny<CancellationToken>()))
                .ReturnsAsync(new[] { signIn }).ReturnsAsync(Array.Empty<LoginAuditLog>());
            Storage.Setup(s => s.UploadAsync(It.IsAny<Stream>(), "audit-2024-10.zip", "audit-archives", It.IsAny<CancellationToken>()))
                .Callback<Stream, string, string, CancellationToken>((s, _, _, _) => { using var m = new MemoryStream(); s.CopyTo(m); Uploaded = m.ToArray(); })
                .ReturnsAsync("stored/audit-2024-10.zip");
            Archives.Setup(a => a.AddAsync(It.IsAny<AuditArchive>(), It.IsAny<CancellationToken>()))
                .Callback<AuditArchive, CancellationToken>((a, _) => Saved = a).ReturnsAsync((AuditArchive a, CancellationToken _) => a);
        }

        public AuditArchiver Build() => new(Logs.Object, Archives.Object, Tenants.Object, Storage.Object, UnitOfWork.Object, Tenant.Object,
            Clock.Object, NullLogger<AuditArchiver>.Instance);
    }

    [Fact]
    public async Task A_month_is_written_stored_and_then_exactly_its_rows_deleted()
    {
        var a = new Archiver();
        a.Logs.Setup(l => l.DeleteArchivedAsync(TenantId, It.IsAny<DateTimeOffset>(), It.IsAny<DateTimeOffset>(), 9, 3, It.IsAny<CancellationToken>()))
            .ReturnsAsync((2, 1));

        var run = await a.Build().ArchiveDueAsync();

        run.Months.Should().Equal("October 2024");
        a.Saved!.Entries.Should().Be(2);
        a.Saved.SignIns.Should().Be(1);
        a.Saved.FilePath.Should().Be("stored/audit-2024-10.zip");
        a.Saved.SizeBytes.Should().Be(a.Uploaded.Length);
        a.Saved.Sha256.Should().Be(Convert.ToHexStringLower(SHA256.HashData(a.Uploaded)));
        using var zip = new ZipArchive(new MemoryStream(a.Uploaded));
        zip.Entries.Select(e => e.Name).Should().Equal("audit-trail-2024-10.csv", "sign-ins-2024-10.csv");
        var trail = new StreamReader(zip.Entries[0].Open(), Encoding.UTF8).ReadToEnd().Split("\r\n", StringSplitOptions.RemoveEmptyEntries)
            .SelectMany(l => l.Split('\n', StringSplitOptions.RemoveEmptyEntries)).ToList();
        trail.Should().HaveCount(3);
        trail[1].Should().StartWith("5,2024-10-03 00:00:00 +05:30,Updated,Employee,12,3,4,hr@acme.test,No,10.0.0.1,tests,");
        trail[1].Should().EndWith("\"{\"\"City\"\":\"\"Pune\"\"}\",\"{\"\"City\"\":\"\"=cmd\"\"}\"");
        trail[2].Should().StartWith("9,").And.Contain(",Deleted,Holiday,8,3,,,No,");
        new StreamReader(zip.Entries[1].Open()).ReadToEnd().Should().Contain("3,").And.Contain("hr@acme.test,No,10.0.0.1,tests,Wrong password");
        a.UnitOfWork.Verify(u => u.CommitTransactionAsync(It.IsAny<CancellationToken>()), Times.Once);
        a.Storage.Verify(s => s.DeleteAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task When_the_rows_deleted_are_not_the_rows_written_nothing_is_kept()
    {
        var a = new Archiver();
        a.Logs.Setup(l => l.DeleteArchivedAsync(TenantId, It.IsAny<DateTimeOffset>(), It.IsAny<DateTimeOffset>(), 9, 3, It.IsAny<CancellationToken>()))
            .ReturnsAsync((3, 1));

        await a.Invoking(x => x.Build().ArchiveDueAsync()).Should().ThrowAsync<InvalidOperationException>();

        a.UnitOfWork.Verify(u => u.RollbackTransactionAsync(It.IsAny<CancellationToken>()), Times.Once);
        a.UnitOfWork.Verify(u => u.CommitTransactionAsync(It.IsAny<CancellationToken>()), Times.Never);
        a.UnitOfWork.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
        a.Storage.Verify(s => s.DeleteAsync("stored/audit-2024-10.zip", It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task A_month_already_archived_is_left_alone()
    {
        var a = new Archiver();
        a.Archives.Setup(x => x.ExistsAsync(TenantId, 2024, 10, It.IsAny<CancellationToken>())).ReturnsAsync(true);

        (await a.Build().ArchiveDueAsync()).Months.Should().BeEmpty();

        a.Storage.VerifyNoOtherCalls();
        a.Logs.Verify(l => l.DeleteArchivedAsync(It.IsAny<int>(), It.IsAny<DateTimeOffset>(), It.IsAny<DateTimeOffset>(), It.IsAny<int>(), It.IsAny<int>(),
            It.IsAny<CancellationToken>()), Times.Never);
    }

    [Theory]
    [InlineData("zip bytes", true)]
    [InlineData("changed bytes", false)]
    public async Task An_archive_is_served_only_while_its_file_matches_its_hash(string onDisk, bool served)
    {
        var archives = new Mock<IAuditArchiveRepository>();
        var storage = new Mock<IFileStorageService>();
        var tenant = new Mock<ITenantContext>();
        tenant.Setup(t => t.TenantId).Returns(TenantId);
        var archive = AuditArchive.Create(2024, 10, 2, 1, "stored/audit-2024-10.zip", 9,
            Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes("zip bytes"))), Now);
        archives.Setup(a => a.GetAsync(TenantId, FakeEntityIdResolver.Uuid(4), It.IsAny<CancellationToken>())).ReturnsAsync(archive);
        storage.Setup(s => s.OpenReadAsync("stored/audit-2024-10.zip", It.IsAny<CancellationToken>()))
            .ReturnsAsync(() => new MemoryStream(Encoding.UTF8.GetBytes(onDisk)));
        var handler = new AuditRetentionHandlers(Mock.Of<IAuditLogRepository>(), archives.Object, Mock.Of<IGenericRepository<Tenant>>(),
            Mock.Of<IUserRepository>(), Mock.Of<IAuditArchiver>(), storage.Object, Mock.Of<IUnitOfWork>(), tenant.Object,
            Mock.Of<ICurrentUserService>(), Mock.Of<IClientInfo>(), Mock.Of<IDateTimeProvider>());

        var result = await handler.Handle(new DownloadAuditArchiveQuery(FakeEntityIdResolver.Uuid(4)), default);

        result.IsSuccess.Should().Be(served);
        if (served) result.Data!.FileName.Should().Be("audit-2024-10.zip");
        else result.Message.Should().Be(AuditLogMessages.ArchiveChanged);
        (await handler.Handle(new DownloadAuditArchiveQuery(FakeEntityIdResolver.Uuid(5)), default)).Message.Should().Be(AuditLogMessages.ArchiveNotFound);
    }
}
