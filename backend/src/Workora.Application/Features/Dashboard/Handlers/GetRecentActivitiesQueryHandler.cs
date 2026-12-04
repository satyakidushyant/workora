using MediatR;
using Workora.Application.Common.Interfaces;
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

    /// <summary>
    /// Initializes a new instance of the <see cref="GetRecentActivitiesQueryHandler"/> class.
    /// </summary>
    public GetRecentActivitiesQueryHandler(IAuditLogRepository auditLogRepository, ITenantContext tenant)
    {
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

        var dtos = logs.Select(l => new RecentActivityDto(
            l.Id,
            l.ActorEmail,
            l.Action,
            l.EntityName,
            l.EntityId,
            l.Timestamp)).ToList();

        return ApiResponse<IReadOnlyList<RecentActivityDto>>.Success(dtos);
    }
}
