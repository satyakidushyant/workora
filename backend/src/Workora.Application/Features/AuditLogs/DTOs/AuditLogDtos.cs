using Workora.Application.Common.Auditing;
using Workora.Application.Common.Models;
using Workora.Domain.Entities;

namespace Workora.Application.Features.AuditLogs.DTOs;

/// <summary>An audit entry: who did what to which record, when and from where, with the fields before and after.</summary>
public sealed record AuditLogDto(
    int Id,
    DateTimeOffset At,
    string Action,
    string EntityName,
    string? EntityId,
    int? UserId,
    string? ActorEmail,
    bool ViaSupport,
    Guid? CompanyId,
    string? IpAddress,
    string? UserAgent,
    IReadOnlyList<AuditChange> Changes)
{
    /// <summary>Maps an entry; <paramref name="companies"/> gives the uuid of each company id (FR-AC.17).</summary>
    public static AuditLogDto From(AuditLog a, IReadOnlyDictionary<int, Guid> companies) => new(a.Id, a.Timestamp, a.Action, a.EntityName, a.EntityId,
        a.UserId, a.ActorEmail, a.ViaSupport, a.CompanyId is int id && companies.TryGetValue(id, out var uuid) ? uuid : null, a.IpAddress, a.UserAgent,
        AuditRules.Changes(a.OldValues, a.NewValues));
}

/// <summary>A page of audit entries.</summary>
public sealed record AuditLogPageDto(IReadOnlyList<AuditLogDto> Items, int TotalCount, int PageNumber, int PageSize);

/// <summary>Someone found in the audit log.</summary>
public sealed record AuditUserDto(int Id, string Email);

/// <summary>Values for the audit log filters.</summary>
public sealed record AuditOptionsDto(IReadOnlyList<string> EntityNames, IReadOnlyList<string> Actions, IReadOnlyList<AuditUserDto> Users);

/// <summary>A sign-in attempt.</summary>
public sealed record SignInDto(int Id, DateTimeOffset At, string Email, bool IsSuccess, string? Details, string IpAddress, string UserAgent)
{
    /// <summary>Maps an attempt.</summary>
    public static SignInDto From(LoginAuditLog l) => new(l.Id, l.CreatedAt, l.Email, l.IsSuccess, l.Details, l.IpAddress, l.UserAgent);
}

/// <summary>A page of sign-in attempts with the failed count over the dates and search.</summary>
public sealed record SignInPageDto(IReadOnlyList<SignInDto> Items, int TotalCount, int PageNumber, int PageSize, int Failed);

/// <summary>The audit log as an Excel file.</summary>
public sealed record AuditExportFile(Stream Content, string FileName, string ContentType) : IFileContent;
