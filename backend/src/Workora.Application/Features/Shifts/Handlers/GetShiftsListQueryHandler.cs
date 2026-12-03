using AutoMapper;
using MediatR;
using Workora.Application.Common.Interfaces;
using Workora.Application.Features.Shifts.DTOs;
using Workora.Application.Features.Shifts.Queries;
using Workora.Domain.Interfaces;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Shifts.Handlers;

/// <summary>
/// Handler for <see cref="GetShiftsListQuery"/>.
/// </summary>
public class GetShiftsListQueryHandler : IRequestHandler<GetShiftsListQuery, ApiResponse<PagedResponse<ShiftDto>>>
{
    private readonly IShiftRepository _shiftRepository;
    private readonly ITenantContext _tenantContext;
    private readonly IMapper _mapper;

    /// <summary>
    /// Initializes a new instance of the <see cref="GetShiftsListQueryHandler"/> class.
    /// </summary>
    public GetShiftsListQueryHandler(
        IShiftRepository shiftRepository,
        ITenantContext tenantContext,
        IMapper mapper)
    {
        _shiftRepository = shiftRepository;
        _tenantContext = tenantContext;
        _mapper = mapper;
    }

    /// <inheritdoc />
    public async Task<ApiResponse<PagedResponse<ShiftDto>>> Handle(GetShiftsListQuery request, CancellationToken cancellationToken)
    {
        var targetCompanyId = _tenantContext.ResolveCompanyId(request.CompanyId);

        var shifts = await _shiftRepository.GetPagedListAsync(
            request.PageNumber,
            request.PageSize,
            request.SearchTerm,
            targetCompanyId,
            cancellationToken);

        var totalCount = await _shiftRepository.GetCountAsync(
            request.SearchTerm,
            targetCompanyId,
            cancellationToken);

        var dtos = _mapper.Map<IReadOnlyList<ShiftDto>>(shifts);
        var paged = new PagedResponse<ShiftDto>(dtos, totalCount, request.PageNumber, request.PageSize);

        return ApiResponse<PagedResponse<ShiftDto>>.Success(paged);
    }
}
