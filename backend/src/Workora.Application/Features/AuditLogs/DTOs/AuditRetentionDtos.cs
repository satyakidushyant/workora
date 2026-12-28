using Workora.Application.Features.AuditLogs.Common;
using Workora.Domain.Entities;

namespace Workora.Application.Features.AuditLogs.DTOs;

/// <summary>One archived month.</summary>
public sealed record AuditArchiveDto(Guid Id, int PeriodYear, int PeriodMonth, string Month, int Entries, int SignIns, long SizeBytes, string Sha256,
    DateTimeOffset ArchivedAt)
{
    /// <summary>Maps an archive.</summary>
    public static AuditArchiveDto From(AuditArchive a) =>
        new(a.Uuid, a.PeriodYear, a.PeriodMonth, AuditRetention.MonthName(a.PeriodYear, a.PeriodMonth), a.Entries, a.SignIns, a.SizeBytes, a.Sha256, a.ArchivedAt);
}

/// <summary>
/// How long the live audit log keeps entries, what is due for archiving and the archives. <see cref="ArchiveBefore"/> is the first day
/// kept; <see cref="DueMonths"/> counts the months before it that still hold entries.
/// </summary>
public sealed record AuditRetentionDto(int KeepMonths, int MinMonths, int MaxMonths, DateOnly ArchiveBefore, DateOnly? OldestEntry, int DueMonths,
    IReadOnlyList<AuditArchiveDto> Archives, bool CanManage);
