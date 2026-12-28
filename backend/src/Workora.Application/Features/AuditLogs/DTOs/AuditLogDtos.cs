using Workora.Application.Common.Auditing;
using Workora.Application.Common.Models;
using Workora.Application.Features.AuditLogs.Common;
using Workora.Domain.Entities;

namespace Workora.Application.Features.AuditLogs.DTOs;

/// <summary>
/// An audit entry: who did what to which record, when and from where, with the fields before and after. <c>EntityId</c> is the record's
/// uuid, or null when the record is gone or has no id of its own.
/// </summary>
public sealed record AuditLogDto(
    Guid Id,
    DateTimeOffset At,
    string Action,
    string EntityName,
    string? EntityId,
    Guid? UserId,
    string? ActorEmail,
    bool ViaSupport,
    Guid? CompanyId,
    string? IpAddress,
    string? UserAgent,
    IReadOnlyList<AuditChange> Changes)
{
    /// <summary>Maps an entry.</summary>
    /// <param name="a">The entry.</param>
    /// <param name="companies">The uuid of each company id (FR-AC.17).</param>
    /// <param name="ids">The uuids of the entry's record, user and field values.</param>
    /// <returns>The DTO.</returns>
    public static AuditLogDto From(AuditLog a, IReadOnlyDictionary<int, Guid> companies, AuditIds ids) => new(a.Uuid, a.Timestamp, a.Action, a.EntityName, ids.RecordId(a),
        ids.UserId(a), a.ActorEmail, a.ViaSupport, a.CompanyId is int id && companies.TryGetValue(id, out var uuid) ? uuid : null, a.IpAddress, a.UserAgent,
        ids.Changes(a));
}

/// <summary>A page of audit entries.</summary>
public sealed record AuditLogPageDto(IReadOnlyList<AuditLogDto> Items, int TotalCount, int PageNumber, int PageSize);

/// <summary>Someone found in the audit log.</summary>
public sealed record AuditUserDto(Guid Id, string Email);

/// <summary>Values for the audit log filters.</summary>
public sealed record AuditOptionsDto(IReadOnlyList<string> EntityNames, IReadOnlyList<string> Actions, IReadOnlyList<AuditUserDto> Users);

/// <summary>A sign-in attempt.</summary>
public sealed record SignInDto(Guid Id, DateTimeOffset At, string Email, bool IsSuccess, string? Details, string IpAddress, string UserAgent)
{
    /// <summary>Maps an attempt.</summary>
    public static SignInDto From(LoginAuditLog l) => new(l.Uuid, l.CreatedAt, l.Email, l.IsSuccess, l.Details, l.IpAddress, l.UserAgent);
}

/// <summary>A page of sign-in attempts with the failed count over the dates and search.</summary>
public sealed record SignInPageDto(IReadOnlyList<SignInDto> Items, int TotalCount, int PageNumber, int PageSize, int Failed);

/// <summary>The audit log as an Excel file.</summary>
public sealed record AuditExportFile(Stream Content, string FileName, string ContentType) : IFileContent;
