using System.Globalization;
using MediatR;
using Workora.Application.Common.Export;
using Workora.Application.Common.Identifiers;
using Workora.Application.Common.Interfaces;
using Workora.Application.Features.AuditLogs.Common;
using Workora.Application.Features.AuditLogs.DTOs;
using Workora.Application.Features.AuditLogs.Queries;
using Workora.Domain.Entities;
using Workora.Domain.Interfaces;
using Workora.Shared.Constants.Domain;
using Workora.Shared.Constants.Messages;
using Workora.Shared.Responses;

namespace Workora.Application.Features.AuditLogs.Handlers;

/// <summary>Handler for reading the organization's audit trail and sign-in history. Only the current tenant's rows are read.</summary>
public class AuditLogQueryHandlers :
    IRequestHandler<GetAuditLogsQuery, ApiResponse<AuditLogPageDto>>,
    IRequestHandler<ExportAuditLogsQuery, ApiResponse<AuditExportFile>>,
    IRequestHandler<GetAuditLogQuery, ApiResponse<AuditLogDto>>,
    IRequestHandler<GetAuditOptionsQuery, ApiResponse<AuditOptionsDto>>,
    IRequestHandler<GetRecordHistoryQuery, ApiResponse<IReadOnlyList<AuditLogDto>>>,
    IRequestHandler<GetSignInsQuery, ApiResponse<SignInPageDto>>
{
    private const int HistoryLimit = 200;
    private const string NoRecord = "-1";
    private static readonly TimeSpan India = TimeSpan.FromHours(5.5);
    private readonly IAuditLogRepository _logs;
    private readonly ITenantContext _tenant;
    private readonly IDateTimeProvider _clock;
    private readonly IEntityIdResolver _ids;
    private readonly IAuditRecordIds _records;

    /// <summary>Initializes a new instance of the handler.</summary>
    /// <param name="logs">The audit log repository.</param>
    /// <param name="tenant">The tenant context.</param>
    /// <param name="clock">The clock.</param>
    /// <param name="ids">The uuid/id resolver.</param>
    /// <param name="records">The lookup between the keys in the trail and uuids.</param>
    public AuditLogQueryHandlers(IAuditLogRepository logs, ITenantContext tenant, IDateTimeProvider clock, IEntityIdResolver ids, IAuditRecordIds records)
    {
        _records = records;
        _ids = ids;
        _logs = logs;
        _tenant = tenant;
        _clock = clock;
    }

    /// <summary>The start of an India day, in UTC.</summary>
    internal static DateTimeOffset DayStart(DateOnly date) => new DateTimeOffset(date.ToDateTime(TimeOnly.MinValue), India).ToUniversalTime();

    private static DateTimeOffset? From(DateOnly? d) => d.HasValue ? DayStart(d.Value) : null;

    private static DateTimeOffset? To(DateOnly? d) => d.HasValue ? DayStart(d.Value.AddDays(1)) : null;

    private async Task<AuditLogFilter> FilterAsync(IAuditFilter q, CancellationToken cancellationToken)
    {
        int? userId = q.UserId is { } user ? (await _records.FindAsync(nameof(User), user, cancellationToken))?.Id ?? EntityIdResolverExtensions.NoMatch : null;
        return await WithRecordAsync(new AuditLogFilter(From(q.From), To(q.To), Blank(q.EntityName), null, Blank(q.Action), userId,
            q.CurrentCompanyOnly ? _tenant.CompanyId : null, Blank(q.SearchTerm)), Blank(q.EntityId), cancellationToken);
    }

    // The trail holds keys. A uuid is looked up; a number is only the id of a record the API still knows by number.
    private async Task<AuditLogFilter> WithRecordAsync(AuditLogFilter filter, string? entityId, CancellationToken cancellationToken)
    {
        if (entityId == null) return filter;
        if (Guid.TryParse(entityId, out var uuid))
        {
            return await _records.FindAsync(filter.EntityName, uuid, cancellationToken) is { } found
                ? filter with { EntityName = found.Record, EntityId = found.Id.ToString(CultureInfo.InvariantCulture) }
                : filter with { EntityId = NoRecord };
        }

        return filter with { EntityId = entityId, ExceptEntityNames = _records.Records };
    }

    private static string? Blank(string? s) => string.IsNullOrWhiteSpace(s) ? null : s.Trim();

    // Maps entries with the uuids behind their keys (one query for the page and kind of record).
    private async Task<List<AuditLogDto>> DtosAsync(IEnumerable<AuditLog> entries, CancellationToken cancellationToken)
    {
        var list = entries.ToList();
        var companies = await _ids.FindUuidsAsync<Company>(list.Where(a => a.CompanyId.HasValue).Select(a => a.CompanyId!.Value), cancellationToken);
        var ids = await AuditIds.LoadAsync(_records, list, withChanges: true, cancellationToken);
        return list.Select(a => AuditLogDto.From(a, companies, ids)).ToList();
    }

    /// <inheritdoc />
    public async Task<ApiResponse<AuditLogPageDto>> Handle(GetAuditLogsQuery request, CancellationToken cancellationToken)
    {
        if (!_tenant.HasTenant) return ApiResponse<AuditLogPageDto>.Fail(AuditLogMessages.NoTenant);
        var (items, total) = await _logs.GetPagedAsync(_tenant.TenantId!.Value, await FilterAsync(request, cancellationToken), request.PageNumber, request.PageSize, cancellationToken);
        return ApiResponse<AuditLogPageDto>.Success(new AuditLogPageDto(await DtosAsync(items, cancellationToken), total, request.PageNumber, request.PageSize));
    }

    /// <inheritdoc />
    public async Task<ApiResponse<AuditExportFile>> Handle(ExportAuditLogsQuery request, CancellationToken cancellationToken)
    {
        if (!_tenant.HasTenant) return ApiResponse<AuditExportFile>.Fail(AuditLogMessages.NoTenant);
        var (items, total) = await _logs.GetForExportAsync(_tenant.TenantId!.Value, await FilterAsync(request, cancellationToken), AuditLimits.MaxExportRows, cancellationToken);
        if (total > AuditLimits.MaxExportRows) return ApiResponse<AuditExportFile>.Fail(AuditLogMessages.ExportTooLarge);

        var rows = new List<IReadOnlyList<object?>>();
        foreach (var a in await DtosAsync(items, cancellationToken))
        {
            var changes = string.Join("; ", a.Changes.Select(c => a.Action == AuditLimits.Updated ? $"{c.Field}: {c.Old} → {c.New}" : $"{c.Field}: {c.New ?? c.Old}"));
            rows.Add(new object?[] { a.At.ToOffset(India).ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture), a.ActorEmail, a.ViaSupport ? "Yes" : "",
                a.Action, a.EntityName, a.EntityId, changes, a.IpAddress });
        }
        var sheet = new XlsxSheet("Audit log", new[] { "Time (IST)", "By", "Support", "Action", "Record", "Record id", "Changes", "IP address" }, rows);
        var name = $"audit-log-{_clock.UtcNow.ToOffset(India):yyyy-MM-dd}.xlsx";
        return ApiResponse<AuditExportFile>.Success(new AuditExportFile(XlsxWriter.Write(new[] { sheet }), name, XlsxWriter.ContentType));
    }

    /// <inheritdoc />
    public async Task<ApiResponse<AuditLogDto>> Handle(GetAuditLogQuery request, CancellationToken cancellationToken)
    {
        if (!_tenant.HasTenant) return ApiResponse<AuditLogDto>.Fail(AuditLogMessages.NoTenant);
        var entry = await _logs.GetAsync(_tenant.TenantId!.Value, request.Id, cancellationToken);
        return entry == null ? ApiResponse<AuditLogDto>.Fail(AuditLogMessages.NotFound) : ApiResponse<AuditLogDto>.Success((await DtosAsync([entry], cancellationToken))[0]);
    }

    /// <inheritdoc />
    public async Task<ApiResponse<AuditOptionsDto>> Handle(GetAuditOptionsQuery request, CancellationToken cancellationToken)
    {
        if (!_tenant.HasTenant) return ApiResponse<AuditOptionsDto>.Fail(AuditLogMessages.NoTenant);
        var (names, actions, users) = await _logs.GetOptionsAsync(_tenant.TenantId!.Value, cancellationToken);
        var uuids = await _records.FindUuidsAsync(users.Select(u => (nameof(User), u.Id)), cancellationToken);
        return ApiResponse<AuditOptionsDto>.Success(new AuditOptionsDto(names, actions, users.Where(u => uuids.ContainsKey((nameof(User), u.Id)))
            .Select(u => new AuditUserDto(uuids[(nameof(User), u.Id)], u.Email)).ToList()));
    }

    /// <inheritdoc />
    public async Task<ApiResponse<IReadOnlyList<AuditLogDto>>> Handle(GetRecordHistoryQuery request, CancellationToken cancellationToken)
    {
        if (!_tenant.HasTenant) return ApiResponse<IReadOnlyList<AuditLogDto>>.Fail(AuditLogMessages.NoTenant);
        var filter = await WithRecordAsync(new AuditLogFilter(EntityName: request.EntityName.Trim()), request.EntityId.Trim(), cancellationToken);
        var (items, _) = await _logs.GetPagedAsync(_tenant.TenantId!.Value, filter, 1, HistoryLimit, cancellationToken);
        return ApiResponse<IReadOnlyList<AuditLogDto>>.Success(await DtosAsync(items, cancellationToken));
    }

    /// <inheritdoc />
    public async Task<ApiResponse<SignInPageDto>> Handle(GetSignInsQuery request, CancellationToken cancellationToken)
    {
        if (!_tenant.HasTenant) return ApiResponse<SignInPageDto>.Fail(AuditLogMessages.NoTenant);
        var (items, total, failed) = await _logs.GetSignInsPagedAsync(_tenant.TenantId!.Value, From(request.From), To(request.To), request.Success,
            Blank(request.SearchTerm), request.PageNumber, request.PageSize, cancellationToken);
        return ApiResponse<SignInPageDto>.Success(new SignInPageDto(items.Select(SignInDto.From).ToList(), total, request.PageNumber, request.PageSize, failed));
    }
}
