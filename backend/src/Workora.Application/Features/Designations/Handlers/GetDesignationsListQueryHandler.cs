using AutoMapper;
using MediatR;
using Workora.Application.Common.Interfaces;
using Workora.Application.Features.Designations.DTOs;
using Workora.Application.Features.Designations.Queries;
using Workora.Domain.Interfaces;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Designations.Handlers;

/// <summary>
/// Handler for <see cref="GetDesignationsListQuery"/>.
/// </summary>
public class GetDesignationsListQueryHandler : IRequestHandler<GetDesignationsListQuery, ApiResponse<PagedResponse<DesignationDto>>>
{
    private readonly IDesignationRepository _designationRepository;
    private readonly ITenantContext _tenantContext;
    private readonly IMapper _mapper;

    /// <summary>
    /// Initializes a new instance of the <see cref="GetDesignationsListQueryHandler"/> class.
    /// </summary>
    public GetDesignationsListQueryHandler(
        IDesignationRepository designationRepository,
        ITenantContext tenantContext,
        IMapper mapper)
    {
        _designationRepository = designationRepository;
        _tenantContext = tenantContext;
        _mapper = mapper;
    }

    /// <inheritdoc />
    public async Task<ApiResponse<PagedResponse<DesignationDto>>> Handle(GetDesignationsListQuery request, CancellationToken cancellationToken)
    {
        var targetCompanyId = _tenantContext.ResolveCompanyId(request.CompanyId);

        var designations = await _designationRepository.GetPagedListAsync(
            request.PageNumber,
            request.PageSize,
            request.SearchTerm,
            request.DepartmentId,
            targetCompanyId,
            cancellationToken);

        var totalCount = await _designationRepository.GetCountAsync(
            request.SearchTerm,
            request.DepartmentId,
            targetCompanyId,
            cancellationToken);

        var dtos = _mapper.Map<IReadOnlyList<DesignationDto>>(designations);
        var paged = new PagedResponse<DesignationDto>(dtos, totalCount, request.PageNumber, request.PageSize);

        return ApiResponse<PagedResponse<DesignationDto>>.Success(paged);
    }
}
