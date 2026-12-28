using MediatR;
using Workora.Application.Features.AuditLogs.DTOs;
using Workora.Shared.Responses;

namespace Workora.Application.Features.AuditLogs.Queries;

/// <summary>Filters shared by the audit list and its export; dates are India dates, both ends included.</summary>
public interface IAuditFilter
{
    /// <summary>First day.</summary>
    DateOnly? From { get; }

    /// <summary>Last day.</summary>
    DateOnly? To { get; }

    /// <summary>Kind of record, e.g. Employee.</summary>
    string? EntityName { get; }

    /// <summary>The record's id: its uuid, or its number for a record the API still knows by number.</summary>
    string? EntityId { get; }

    /// <summary>Created, Updated, Deleted, Restored, SupportAccess, SupportWrite.</summary>
    string? Action { get; }

    /// <summary>Who did it.</summary>
    Guid? UserId { get; }

    /// <summary>Text in the person's email, the record or the values.</summary>
    string? SearchTerm { get; }

    /// <summary>Only the active company's records and organization-wide ones.</summary>
    bool CurrentCompanyOnly { get; }
}

/// <summary>A page of the organization's audit entries, newest first.</summary>
public sealed record GetAuditLogsQuery(DateOnly? From = null, DateOnly? To = null, string? EntityName = null, string? EntityId = null,
    string? Action = null, Guid? UserId = null, string? SearchTerm = null, bool CurrentCompanyOnly = false, int PageNumber = 1, int PageSize = 25)
    : IAuditFilter, IRequest<ApiResponse<AuditLogPageDto>>;

/// <summary>The matching entries (at most 10,000) as an Excel file.</summary>
public sealed record ExportAuditLogsQuery(DateOnly? From = null, DateOnly? To = null, string? EntityName = null, string? EntityId = null,
    string? Action = null, Guid? UserId = null, string? SearchTerm = null, bool CurrentCompanyOnly = false)
    : IAuditFilter, IRequest<ApiResponse<AuditExportFile>>;

/// <summary>One audit entry.</summary>
public sealed record GetAuditLogQuery(Guid Id) : IRequest<ApiResponse<AuditLogDto>>;

/// <summary>The record names, actions and people in the audit log.</summary>
public sealed record GetAuditOptionsQuery : IRequest<ApiResponse<AuditOptionsDto>>;

/// <summary>A record's history, newest first (at most 200 entries).</summary>
public sealed record GetRecordHistoryQuery(string EntityName, string EntityId) : IRequest<ApiResponse<IReadOnlyList<AuditLogDto>>>;

/// <summary>A page of the organization's sign-in attempts, newest first.</summary>
public sealed record GetSignInsQuery(DateOnly? From = null, DateOnly? To = null, bool? Success = null, string? SearchTerm = null, int PageNumber = 1,
    int PageSize = 25) : IRequest<ApiResponse<SignInPageDto>>;
