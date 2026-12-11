using System.Globalization;
using MediatR;
using Workora.Application.Common.Export;
using Workora.Application.Common.Identifiers;
using Workora.Application.Common.Interfaces;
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
    private static readonly TimeSpan India = TimeSpan.FromHours(5.5);
    private readonly IAuditLogRepository _logs;
    private readonly ITenantContext _tenant;
    private readonly IDateTimeProvider _clock;
    private readonly IEntityIdResolver _ids;

    /// <summary>Initializes a new instance of the handler.</summary>
    public AuditLogQueryHandlers(IAuditLogRepository logs, ITenantContext tenant, IDateTimeProvider clock, IEntityIdResolver ids)
    {
        _ids = ids;
        _logs = logs;
        _tenant = tenant;
        _clock = clock;
    }

    /// <summary>The start of an India day, in UTC.</summary>
    internal static DateTimeOffset DayStart(DateOnly date) => new DateTimeOffset(date.ToDateTime(TimeOnly.MinValue), India).ToUniversalTime();

    private static DateTimeOffset? From(DateOnly? d) => d.HasValue ? DayStart(d.Value) : null;

    private static DateTimeOffset? To(DateOnly? d) => d.HasValue ? DayStart(d.Value.AddDays(1)) : null;

    private AuditLogFilter Filter(IAuditFilter q) => new(From(q.From), To(q.To), Blank(q.EntityName), Blank(q.EntityId), Blank(q.Action), q.UserId,
        q.CurrentCompanyOnly ? _tenant.CompanyId : null, Blank(q.SearchTerm));

    private static string? Blank(string? s) => string.IsNullOrWhiteSpace(s) ? null : s.Trim();

    // Maps entries with their company uuids (one query for the page).
    private async Task<List<AuditLogDto>> DtosAsync(IEnumerable<AuditLog> entries, CancellationToken cancellationToken)
    {
        var list = entries.ToList();
        var companies = await _ids.FindUuidsAsync<Company>(list.Where(a => a.CompanyId.HasValue).Select(a => a.CompanyId!.Value), cancellationToken);
        return list.Select(a => AuditLogDto.From(a, companies)).ToList();
    }

    /// <inheritdoc />
    public async Task<ApiResponse<AuditLogPageDto>> Handle(GetAuditLogsQuery request, CancellationToken cancellationToken)
    {
        if (!_tenant.HasTenant) return ApiResponse<AuditLogPageDto>.Fail(AuditLogMessages.NoTenant);
        var (items, total) = await _logs.GetPagedAsync(_tenant.TenantId!.Value, Filter(request), request.PageNumber, request.PageSize, cancellationToken);
        return ApiResponse<AuditLogPageDto>.Success(new AuditLogPageDto(await DtosAsync(items, cancellationToken), total, request.PageNumber, request.PageSize));
    }

    /// <inheritdoc />
    public async Task<ApiResponse<AuditExportFile>> Handle(ExportAuditLogsQuery request, CancellationToken cancellationToken)
    {
        if (!_tenant.HasTenant) return ApiResponse<AuditExportFile>.Fail(AuditLogMessages.NoTenant);
        var (items, total) = await _logs.GetForExportAsync(_tenant.TenantId!.Value, Filter(request), AuditLimits.MaxExportRows, cancellationToken);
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
        return ApiResponse<AuditOptionsDto>.Success(new AuditOptionsDto(names, actions, users.Select(u => new AuditUserDto(u.Id, u.Email)).ToList()));
    }

    /// <inheritdoc />
    public async Task<ApiResponse<IReadOnlyList<AuditLogDto>>> Handle(GetRecordHistoryQuery request, CancellationToken cancellationToken)
    {
        if (!_tenant.HasTenant) return ApiResponse<IReadOnlyList<AuditLogDto>>.Fail(AuditLogMessages.NoTenant);
        var (items, _) = await _logs.GetPagedAsync(_tenant.TenantId!.Value, new AuditLogFilter(EntityName: request.EntityName.Trim(), EntityId: request.EntityId.Trim()),
            1, HistoryLimit, cancellationToken);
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
