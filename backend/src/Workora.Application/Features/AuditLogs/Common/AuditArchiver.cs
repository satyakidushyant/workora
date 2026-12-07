using System.IO.Compression;
using System.Security.Cryptography;
using System.Text;
using Microsoft.Extensions.Logging;
using Workora.Application.Common.Interfaces;
using Workora.Domain.Entities;
using Workora.Domain.Interfaces;
using Workora.Shared.Constants.Logging;
using Workora.Shared.Constants.Messages;

namespace Workora.Application.Features.AuditLogs.Common;

/// <summary>The months archived by one run, oldest first, e.g. "January 2025".</summary>
public sealed record AuditArchiveRun(IReadOnlyList<string> Months);

/// <summary>Moves the current tenant's audit months older than its keep period out of the live log into archive files.</summary>
public interface IAuditArchiver
{
    /// <summary>Archives every due month of the current tenant (at most <see cref="AuditRetention.MaxMonthsPerRun"/>).</summary>
    Task<AuditArchiveRun> ArchiveDueAsync(CancellationToken cancellationToken = default);
}

/// <summary>
/// Archives one month at a time: the month's audit trail entries and sign-ins are written to a zip of two CSV files (read in batches,
/// through a temporary file), the file is stored, and then, in one transaction, exactly the rows written are deleted and the
/// <see cref="AuditArchive"/> is saved with the file's SHA-256. If anything fails the transaction is rolled back and the stored file
/// removed, so a row is never deleted without being in a saved archive.
/// </summary>
public sealed class AuditArchiver : IAuditArchiver
{
    private const string Module = "audit-archives";
    private readonly IAuditLogRepository _logs;
    private readonly IAuditArchiveRepository _archives;
    private readonly IGenericRepository<Tenant> _tenants;
    private readonly IFileStorageService _storage;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ITenantContext _tenant;
    private readonly IDateTimeProvider _clock;
    private readonly ILogger<AuditArchiver> _logger;

    /// <summary>Initializes a new instance of the <see cref="AuditArchiver"/> class.</summary>
    public AuditArchiver(IAuditLogRepository logs, IAuditArchiveRepository archives, IGenericRepository<Tenant> tenants, IFileStorageService storage,
        IUnitOfWork unitOfWork, ITenantContext tenant, IDateTimeProvider clock, ILogger<AuditArchiver> logger)
    {
        _logs = logs;
        _archives = archives;
        _tenants = tenants;
        _storage = storage;
        _unitOfWork = unitOfWork;
        _tenant = tenant;
        _clock = clock;
        _logger = logger;
    }

    /// <inheritdoc />
    public async Task<AuditArchiveRun> ArchiveDueAsync(CancellationToken cancellationToken = default)
    {
        var tenantId = _tenant.TenantId ?? throw new InvalidOperationException(AuditLogMessages.NoTenant);
        var tenant = await _tenants.GetByIdAsync(tenantId, cancellationToken) ?? throw new InvalidOperationException(AuditLogMessages.NoTenant);
        var before = AuditRetention.ArchiveBefore(_clock.UtcNow, tenant.AuditKeepMonths);
        var done = new List<string>();
        foreach (var month in AuditRetention.DueMonths(await _logs.GetOldestAsync(tenantId, cancellationToken), before).Take(AuditRetention.MaxMonthsPerRun))
        {
            if (await ArchiveMonthAsync(tenantId, month, cancellationToken)) done.Add(AuditRetention.MonthName(month.Year, month.Month));
        }
        return new AuditArchiveRun(done);
    }

    private async Task<bool> ArchiveMonthAsync(int tenantId, DateOnly month, CancellationToken cancellationToken)
    {
        var from = AuditRetention.Start(month);
        var to = AuditRetention.Start(month.AddMonths(1));
        var (entryCount, signInCount) = await _logs.CountBetweenAsync(tenantId, from, to, cancellationToken);
        if (entryCount + signInCount == 0) return false;
        if (await _archives.ExistsAsync(tenantId, month.Year, month.Month, cancellationToken))
        {
            _logger.LogWarning(AuditLogLogMessages.ArchiveMonthSkipped, month.Year, month.Month, tenantId);
            return false;
        }

        var key = AuditRetention.MonthKey(month.Year, month.Month);
        var temp = Path.GetTempFileName();
        string? stored = null;
        try
        {
            int entries = 0, signIns = 0, maxEntryId = 0, maxSignInId = 0;
            await using (var file = File.Create(temp))
            using (var zip = new ZipArchive(file, ZipArchiveMode.Create))
            {
                await using (var writer = new StreamWriter(zip.CreateEntry($"audit-trail-{key}.csv", CompressionLevel.Optimal).Open(), new UTF8Encoding(true)))
                {
                    await writer.WriteLineAsync(AuditRetention.Csv(AuditRetention.EntryHeader));
                    while (await _logs.GetEntryBatchAsync(tenantId, from, to, maxEntryId, AuditRetention.BatchSize, cancellationToken) is { Count: > 0 } batch)
                    {
                        foreach (var e in batch) await writer.WriteLineAsync(AuditRetention.Csv(AuditRetention.EntryRow(e)));
                        entries += batch.Count;
                        maxEntryId = batch[^1].Id;
                    }
                }
                await using (var writer = new StreamWriter(zip.CreateEntry($"sign-ins-{key}.csv", CompressionLevel.Optimal).Open(), new UTF8Encoding(true)))
                {
                    await writer.WriteLineAsync(AuditRetention.Csv(AuditRetention.SignInHeader));
                    while (await _logs.GetSignInBatchAsync(tenantId, from, to, maxSignInId, AuditRetention.BatchSize, cancellationToken) is { Count: > 0 } batch)
                    {
                        foreach (var s in batch) await writer.WriteLineAsync(AuditRetention.Csv(AuditRetention.SignInRow(s)));
                        signIns += batch.Count;
                        maxSignInId = batch[^1].Id;
                    }
                }
            }

            string sha256;
            long size;
            await using (var read = File.OpenRead(temp))
            {
                sha256 = Convert.ToHexStringLower(await SHA256.HashDataAsync(read, cancellationToken));
                size = read.Length;
            }
            await using (var read = File.OpenRead(temp))
            {
                stored = await _storage.UploadAsync(read, $"audit-{key}.zip", Module, cancellationToken);
            }

            await _unitOfWork.EnsureTransactionAsync(cancellationToken);
            var deleted = await _logs.DeleteArchivedAsync(tenantId, from, to, maxEntryId, maxSignInId, cancellationToken);
            if (deleted != (entries, signIns))
                throw new InvalidOperationException($"Audit month {key}: {entries} entries and {signIns} sign-ins written but {deleted.Entries} and {deleted.SignIns} deleted.");
            await _archives.AddAsync(AuditArchive.Create(month.Year, month.Month, entries, signIns, stored, size, sha256, _clock.UtcNow), cancellationToken);
            await _unitOfWork.SaveChangesAsync(cancellationToken);
            await _unitOfWork.CommitTransactionAsync(cancellationToken);
            return true;
        }
        catch
        {
            await _unitOfWork.RollbackTransactionAsync(CancellationToken.None);
            if (stored != null)
            {
                try { await _storage.DeleteAsync(stored, CancellationToken.None); }
                catch (Exception ex) { _logger.LogWarning(ex, AuditLogLogMessages.ArchiveTenantFailed, tenantId); }
            }
            throw;
        }
        finally
        {
            File.Delete(temp);
        }
    }
}
