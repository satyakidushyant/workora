using MediatR;
using Workora.Application.Common.Identifiers;
using Workora.Application.Common.Interfaces;
using Workora.Application.Features.Designations.DTOs;
using Workora.Application.Features.Designations.Queries;
using Workora.Domain.Entities;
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
    private readonly IEntityIdResolver _ids;

    /// <summary>
    /// Initializes a new instance of the <see cref="GetDesignationsListQueryHandler"/> class.
    /// </summary>
    public GetDesignationsListQueryHandler(
        IDesignationRepository designationRepository,
        ITenantContext tenantContext,
        IEntityIdResolver ids)
    {
        _designationRepository = designationRepository;
        _tenantContext = tenantContext;
        _ids = ids;
    }

    /// <inheritdoc />
    public async Task<ApiResponse<PagedResponse<DesignationDto>>> Handle(GetDesignationsListQuery request, CancellationToken cancellationToken)
    {
        var targetCompanyId = _tenantContext.ResolveCompanyId(await _ids.FilterIdAsync<Company>(request.CompanyId, cancellationToken));
        var departmentId = await _ids.FilterIdAsync<Department>(request.DepartmentId, cancellationToken);

        var designations = await _designationRepository.GetPagedListAsync(
            request.PageNumber,
            request.PageSize,
            request.SearchTerm,
            departmentId,
            targetCompanyId,
            cancellationToken);

        var totalCount = await _designationRepository.GetCountAsync(
            request.SearchTerm,
            departmentId,
            targetCompanyId,
            cancellationToken);

        var dtos = designations.Select(DesignationDto.From).ToList();
        var paged = new PagedResponse<DesignationDto>(dtos, totalCount, request.PageNumber, request.PageSize);

        return ApiResponse<PagedResponse<DesignationDto>>.Success(paged);
    }
}
