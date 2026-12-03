using AutoMapper;
using MediatR;
using Workora.Application.Common.Interfaces;
using Workora.Application.Features.Holidays.DTOs;
using Workora.Application.Features.Holidays.Queries;
using Workora.Domain.Interfaces;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Holidays.Handlers;

/// <summary>
/// Handler for <see cref="GetHolidaysListQuery"/>.
/// </summary>
public class GetHolidaysListQueryHandler : IRequestHandler<GetHolidaysListQuery, ApiResponse<IReadOnlyList<HolidayDto>>>
{
    private readonly IHolidayRepository _holidayRepository;
    private readonly ITenantContext _tenantContext;
    private readonly IMapper _mapper;

    /// <summary>
    /// Initializes a new instance of the <see cref="GetHolidaysListQueryHandler"/> class.
    /// </summary>
    public GetHolidaysListQueryHandler(
        IHolidayRepository holidayRepository,
        ITenantContext tenantContext,
        IMapper mapper)
    {
        _holidayRepository = holidayRepository;
        _tenantContext = tenantContext;
        _mapper = mapper;
    }

    /// <inheritdoc />
    public async Task<ApiResponse<IReadOnlyList<HolidayDto>>> Handle(GetHolidaysListQuery request, CancellationToken cancellationToken)
    {
        var targetCompanyId = _tenantContext.ResolveCompanyId(request.CompanyId);
        var year = request.Year > 0 ? request.Year : DateTime.UtcNow.Year;
        var holidays = await _holidayRepository.GetHolidaysAsync(year, request.BranchId, targetCompanyId, cancellationToken);
        var dtos = _mapper.Map<IReadOnlyList<HolidayDto>>(holidays);
        return ApiResponse<IReadOnlyList<HolidayDto>>.Success(dtos);
    }
}
