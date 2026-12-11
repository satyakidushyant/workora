using AutoMapper;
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
/// Handler for <see cref="GetLeaveRequestsListQuery"/>.
/// </summary>
public class GetLeaveRequestsListQueryHandler : IRequestHandler<GetLeaveRequestsListQuery, ApiResponse<PagedResponse<LeaveRequestDto>>>
{
    private readonly ILeaveRequestRepository _leaveRequestRepository;
    private readonly ITenantContext _tenantContext;
    private readonly IMapper _mapper;
    private readonly IEntityIdResolver _ids;

    /// <summary>
    /// Initializes a new instance of the <see cref="GetLeaveRequestsListQueryHandler"/> class.
    /// </summary>
    public GetLeaveRequestsListQueryHandler(
        ILeaveRequestRepository leaveRequestRepository,
        ITenantContext tenantContext,
        IMapper mapper,
        IEntityIdResolver ids)
    {
        _ids = ids;
        _leaveRequestRepository = leaveRequestRepository;
        _tenantContext = tenantContext;
        _mapper = mapper;
    }

    /// <inheritdoc />
    public async Task<ApiResponse<PagedResponse<LeaveRequestDto>>> Handle(GetLeaveRequestsListQuery request, CancellationToken cancellationToken)
    {
        var targetCompanyId = await _tenantContext.ResolveCompanyIdAsync(_ids, request.CompanyId, cancellationToken);

        var requests = await _leaveRequestRepository.GetPagedListAsync(
            request.PageNumber,
            request.PageSize,
            request.EmployeeId,
            await _ids.FilterIdAsync<Department>(request.DepartmentId, cancellationToken),
            request.Status,
            request.FromDate,
            request.ToDate,
            targetCompanyId,
            cancellationToken);

        var totalCount = await _leaveRequestRepository.GetCountAsync(
            request.EmployeeId,
            await _ids.FilterIdAsync<Department>(request.DepartmentId, cancellationToken),
            request.Status,
            request.FromDate,
            request.ToDate,
            targetCompanyId,
            cancellationToken);

        var dtos = _mapper.Map<IReadOnlyList<LeaveRequestDto>>(requests);
        var paged = new PagedResponse<LeaveRequestDto>(dtos, totalCount, request.PageNumber, request.PageSize);

        return ApiResponse<PagedResponse<LeaveRequestDto>>.Success(paged);
    }
}
