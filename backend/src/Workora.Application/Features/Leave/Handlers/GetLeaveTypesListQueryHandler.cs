using AutoMapper;
using MediatR;
using Workora.Application.Common.Identifiers;
using Workora.Application.Common.Interfaces;
using Workora.Application.Features.Leave.Common;
using Workora.Application.Features.Leave.DTOs;
using Workora.Application.Features.Leave.Queries;
using Workora.Domain.Entities;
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
    private readonly IEntityIdResolver _ids;

    /// <summary>
    /// Initializes a new instance of the <see cref="GetLeaveTypesListQueryHandler"/> class.
    /// </summary>
    public GetLeaveTypesListQueryHandler(ILeaveRequestRepository leaveRequestRepository, IMapper mapper, ITenantContext tenantContext, IEntityIdResolver ids)
    {
        _ids = ids;
        _tenantContext = tenantContext;
        _leaveRequestRepository = leaveRequestRepository;
        _mapper = mapper;
    }

    /// <inheritdoc />
    public async Task<ApiResponse<IReadOnlyList<LeaveTypeDto>>> Handle(GetLeaveTypesListQuery request, CancellationToken cancellationToken)
    {
        var types = await _leaveRequestRepository.GetLeaveTypesAsync(await _tenantContext.ResolveCompanyIdAsync(_ids, request.CompanyId, cancellationToken), cancellationToken);
        var dtos = _mapper.Map<IReadOnlyList<LeaveTypeDto>>(types);
        await LeaveTypeCompanyUuids.FillAsync(_ids, types, dtos, cancellationToken);
        return ApiResponse<IReadOnlyList<LeaveTypeDto>>.Success(dtos);
    }
}
