using MediatR;
using Workora.Application.Common.Identifiers;
using Workora.Application.Common.Interfaces;
using Workora.Application.Features.Dashboard.DTOs;
using Workora.Application.Features.Dashboard.Queries;
using Workora.Domain.Entities;
using Workora.Domain.Interfaces;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Dashboard.Handlers;

/// <summary>
/// Handler for <see cref="GetUpcomingLeavesQuery"/>.
/// </summary>
public class GetUpcomingLeavesQueryHandler : IRequestHandler<GetUpcomingLeavesQuery, ApiResponse<IReadOnlyList<UpcomingLeaveDto>>>
{
    private readonly IAnalyticsRepository _analyticsRepository;
    private readonly ITenantContext _tenantContext;
    private readonly IEntityIdResolver _ids;

    /// <summary>
    /// Initializes a new instance of the <see cref="GetUpcomingLeavesQueryHandler"/> class.
    /// </summary>
    public GetUpcomingLeavesQueryHandler(
        IAnalyticsRepository analyticsRepository,
        ITenantContext tenantContext,
        IEntityIdResolver ids)
    {
        _ids = ids;
        _analyticsRepository = analyticsRepository;
        _tenantContext = tenantContext;
    }

    /// <inheritdoc />
    public async Task<ApiResponse<IReadOnlyList<UpcomingLeaveDto>>> Handle(GetUpcomingLeavesQuery request, CancellationToken cancellationToken)
    {
        var targetCompanyId = await _tenantContext.ResolveCompanyIdAsync(_ids, request.CompanyId, cancellationToken);
        var effectiveCompanyId = targetCompanyId ?? 0;

        if (effectiveCompanyId <= 0 && targetCompanyId.HasValue)
        {
            return ApiResponse<IReadOnlyList<UpcomingLeaveDto>>.Success(Array.Empty<UpcomingLeaveDto>());
        }

        var leaves = await _analyticsRepository.GetUpcomingLeavesAsync(effectiveCompanyId, request.DaysAhead, cancellationToken);

        var dtos = leaves.Select(l => new UpcomingLeaveDto(
            l.Uuid,
            l.Employee?.Uuid ?? Guid.Empty,
            l.Employee != null ? $"{l.Employee.FirstName} {l.Employee.LastName}".Trim() : string.Empty,
            l.LeaveType != null ? l.LeaveType.Name : string.Empty,
            l.StartDate,
            l.EndDate,
            l.DaysCount)).ToList();

        return ApiResponse<IReadOnlyList<UpcomingLeaveDto>>.Success(dtos);
    }
}
