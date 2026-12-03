using AutoMapper;
using MediatR;
using Workora.Application.Common.Interfaces;
using Workora.Application.Features.Leave.DTOs;
using Workora.Application.Features.Leave.Queries;
using Workora.Domain.Interfaces;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Leave.Handlers;

/// <summary>
/// Handler for <see cref="GetLeaveTypesListQuery"/>.
/// </summary>
public class GetLeaveTypesListQueryHandler : IRequestHandler<GetLeaveTypesListQuery, ApiResponse<IReadOnlyList<LeaveTypeDto>>>
{
    private readonly ILeaveRequestRepository _leaveRequestRepository;
    private readonly IMapper _mapper;
    private readonly ITenantContext _tenantContext;

    /// <summary>
    /// Initializes a new instance of the <see cref="GetLeaveTypesListQueryHandler"/> class.
    /// </summary>
    public GetLeaveTypesListQueryHandler(ILeaveRequestRepository leaveRequestRepository, IMapper mapper, ITenantContext tenantContext)
    {
        _tenantContext = tenantContext;
        _leaveRequestRepository = leaveRequestRepository;
        _mapper = mapper;
    }

    /// <inheritdoc />
    public async Task<ApiResponse<IReadOnlyList<LeaveTypeDto>>> Handle(GetLeaveTypesListQuery request, CancellationToken cancellationToken)
    {
        var types = await _leaveRequestRepository.GetLeaveTypesAsync(_tenantContext.ResolveCompanyId(request.CompanyId), cancellationToken);
        var dtos = _mapper.Map<IReadOnlyList<LeaveTypeDto>>(types);
        return ApiResponse<IReadOnlyList<LeaveTypeDto>>.Success(dtos);
    }
}
