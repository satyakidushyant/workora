using MediatR;
using Workora.Application.Common.Identifiers;
using Workora.Application.Common.Interfaces;
using Workora.Application.Features.Leave.DTOs;
using Workora.Application.Features.Leave.Queries;
using Workora.Domain.Entities;
using Workora.Domain.Interfaces;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Leave.Handlers;

/// <summary>
/// Handler for <see cref="GetLeaveCalendarQuery"/>.
/// </summary>
public class GetLeaveCalendarQueryHandler : IRequestHandler<GetLeaveCalendarQuery, ApiResponse<IReadOnlyList<LeaveCalendarItemDto>>>
{
    private readonly ILeaveRequestRepository _leaveRequestRepository;
    private readonly ITenantContext _tenantContext;
    private readonly IEntityIdResolver _ids;

    /// <summary>
    /// Initializes a new instance of the <see cref="GetLeaveCalendarQueryHandler"/> class.
    /// </summary>
    public GetLeaveCalendarQueryHandler(ILeaveRequestRepository leaveRequestRepository, ITenantContext tenantContext, IEntityIdResolver ids)
    {
        _ids = ids;
        _tenantContext = tenantContext;
        _leaveRequestRepository = leaveRequestRepository;
    }

    /// <inheritdoc />
    public async Task<ApiResponse<IReadOnlyList<LeaveCalendarItemDto>>> Handle(GetLeaveCalendarQuery request, CancellationToken cancellationToken)
    {
        var leaves = await _leaveRequestRepository.GetCalendarListAsync(
            request.StartDate, request.EndDate, await _ids.FilterIdAsync<Department>(request.DepartmentId, cancellationToken), _tenantContext.ResolveCompanyId(), request.IncludePending, cancellationToken);

        var items = leaves.Select(l => new LeaveCalendarItemDto(
            l.Uuid,
            l.Employee?.Uuid ?? Guid.Empty,
            l.Employee != null ? $"{l.Employee.FirstName} {l.Employee.LastName}".Trim() : string.Empty,
            l.LeaveType != null ? l.LeaveType.Name : string.Empty,
            l.StartDate,
            l.EndDate,
            l.DaysCount,
            l.Status
        )).ToList();

        return ApiResponse<IReadOnlyList<LeaveCalendarItemDto>>.Success(items);
    }
}
