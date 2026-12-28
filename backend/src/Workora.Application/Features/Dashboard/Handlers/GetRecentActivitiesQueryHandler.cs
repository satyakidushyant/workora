using MediatR;
using Workora.Application.Common.Interfaces;
using Workora.Application.Features.AuditLogs.Common;
using Workora.Application.Features.Dashboard.DTOs;
using Workora.Application.Features.Dashboard.Queries;
using Workora.Domain.Interfaces;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Dashboard.Handlers;

/// <summary>
/// Handler for <see cref="GetRecentActivitiesQuery"/>.
/// </summary>
public class GetRecentActivitiesQueryHandler : IRequestHandler<GetRecentActivitiesQuery, ApiResponse<IReadOnlyList<RecentActivityDto>>>
{
    private readonly IAuditLogRepository _auditLogRepository;
    private readonly ITenantContext _tenant;
    private readonly IAuditRecordIds _records;

    /// <summary>
    /// Initializes a new instance of the <see cref="GetRecentActivitiesQueryHandler"/> class.
    /// </summary>
    /// <param name="auditLogRepository">The audit log repository.</param>
    /// <param name="tenant">The tenant context.</param>
    /// <param name="records">The lookup between the keys in the trail and uuids.</param>
    public GetRecentActivitiesQueryHandler(IAuditLogRepository auditLogRepository, ITenantContext tenant, IAuditRecordIds records)
    {
        _records = records;
        _tenant = tenant;
        _auditLogRepository = auditLogRepository;
    }

    /// <inheritdoc />
    public async Task<ApiResponse<IReadOnlyList<RecentActivityDto>>> Handle(GetRecentActivitiesQuery request, CancellationToken cancellationToken)
    {
        // Only the current organization's trail; the platform scope has none.
        if (!_tenant.HasTenant)
        {
            return ApiResponse<IReadOnlyList<RecentActivityDto>>.Success(Array.Empty<RecentActivityDto>());
        }

        var (logs, _) = await _auditLogRepository.GetPagedAsync(_tenant.TenantId!.Value, new AuditLogFilter(), 1, Math.Clamp(request.Limit, 1, 50),
            cancellationToken);

        var ids = await AuditIds.LoadAsync(_records, logs, withChanges: false, cancellationToken);
        var dtos = logs.Select(l => new RecentActivityDto(
            l.Uuid,
            l.ActorEmail,
            l.Action,
            l.EntityName,
            ids.RecordId(l),
            l.Timestamp)).ToList();

        return ApiResponse<IReadOnlyList<RecentActivityDto>>.Success(dtos);
    }
}
