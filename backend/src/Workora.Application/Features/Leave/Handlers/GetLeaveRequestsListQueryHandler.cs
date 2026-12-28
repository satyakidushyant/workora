using AutoMapper;
using MediatR;
using Workora.Application.Common.Identifiers;
using Workora.Application.Common.Interfaces;
using Workora.Application.Features.Leave.Common;
using Workora.Application.Features.Leave.DTOs;
using Workora.Application.Features.Leave.Queries;
using Workora.Domain.Entities;
using Workora.Domain.Enums;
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
    private readonly ICurrentUserService _currentUserService;
    private readonly IUserRepository _userRepository;
    private readonly IEmployeeRepository _employeeRepository;

    /// <summary>
    /// Initializes a new instance of the <see cref="GetLeaveRequestsListQueryHandler"/> class.
    /// </summary>
    public GetLeaveRequestsListQueryHandler(
        ILeaveRequestRepository leaveRequestRepository,
        ITenantContext tenantContext,
        IMapper mapper,
        IEntityIdResolver ids,
        ICurrentUserService currentUserService,
        IUserRepository userRepository,
        IEmployeeRepository employeeRepository)
    {
        _ids = ids;
        _currentUserService = currentUserService;
        _userRepository = userRepository;
        _employeeRepository = employeeRepository;
        _leaveRequestRepository = leaveRequestRepository;
        _tenantContext = tenantContext;
        _mapper = mapper;
    }

    /// <inheritdoc />
    public async Task<ApiResponse<PagedResponse<LeaveRequestDto>>> Handle(GetLeaveRequestsListQuery request, CancellationToken cancellationToken)
    {
        var targetCompanyId = await _tenantContext.ResolveCompanyIdAsync(_ids, request.CompanyId, cancellationToken);

        var employeeId = await _ids.FilterIdAsync<Employee>(request.EmployeeId, cancellationToken);
        var requests = await _leaveRequestRepository.GetPagedListAsync(
            request.PageNumber,
            request.PageSize,
            employeeId,
            await _ids.FilterIdAsync<Department>(request.DepartmentId, cancellationToken),
            request.Status,
            request.FromDate,
            request.ToDate,
            targetCompanyId,
            cancellationToken);

        var totalCount = await _leaveRequestRepository.GetCountAsync(
            employeeId,
            await _ids.FilterIdAsync<Department>(request.DepartmentId, cancellationToken),
            request.Status,
            request.FromDate,
            request.ToDate,
            targetCompanyId,
            cancellationToken);

        var dtos = await _mapper.ToDtosAsync(requests, _ids, cancellationToken);
        var reviewer = await LeaveReviewer.ResolveAsync(_currentUserService, _userRepository, _employeeRepository, cancellationToken);
        for (var i = 0; i < dtos.Count; i++)
        {
            dtos[i].CanDecide = reviewer.CanDecide(requests[i]);
            dtos[i].CanCancel = requests[i].Status is not (LeaveRequestStatus.Cancelled or LeaveRequestStatus.Rejected)
                && reviewer.CanCancelFor(requests[i]);
        }

        var paged = new PagedResponse<LeaveRequestDto>(dtos, totalCount, request.PageNumber, request.PageSize);

        return ApiResponse<PagedResponse<LeaveRequestDto>>.Success(paged);
    }
}
