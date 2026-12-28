using MediatR;
using Workora.Application.Common.Identifiers;
using Workora.Application.Common.Interfaces;
using Workora.Application.Features.Departments.Common;
using Workora.Application.Features.Departments.DTOs;
using Workora.Application.Features.Departments.Queries;
using Workora.Domain.Entities;
using Workora.Domain.Interfaces;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Departments.Handlers;

/// <summary>
/// Handler for <see cref="GetDepartmentsListQuery"/>.
/// </summary>
public class GetDepartmentsListQueryHandler : IRequestHandler<GetDepartmentsListQuery, ApiResponse<PagedResponse<DepartmentDto>>>
{
    private readonly IDepartmentRepository _departmentRepository;
    private readonly ITenantContext _tenantContext;
    private readonly IEntityIdResolver _ids;

    /// <summary>
    /// Initializes a new instance of the <see cref="GetDepartmentsListQueryHandler"/> class.
    /// </summary>
    public GetDepartmentsListQueryHandler(
        IDepartmentRepository departmentRepository,
        ITenantContext tenantContext,
        IEntityIdResolver ids)
    {
        _departmentRepository = departmentRepository;
        _tenantContext = tenantContext;
        _ids = ids;
    }

    /// <inheritdoc />
    public async Task<ApiResponse<PagedResponse<DepartmentDto>>> Handle(GetDepartmentsListQuery request, CancellationToken cancellationToken)
    {
        var targetCompanyId = _tenantContext.ResolveCompanyId(await _ids.FilterIdAsync<Company>(request.CompanyId, cancellationToken));

        var departments = await _departmentRepository.GetPagedListAsync(
            request.PageNumber,
            request.PageSize,
            request.SearchTerm,
            targetCompanyId,
            cancellationToken);

        var totalCount = await _departmentRepository.GetCountAsync(
            request.SearchTerm,
            targetCompanyId,
            cancellationToken);

        var heads = await _ids.HeadUuidsAsync(departments, cancellationToken);
        var dtos = departments.Select(d => DepartmentDto.From(d, heads)).ToList();
        var paged = new PagedResponse<DepartmentDto>(dtos, totalCount, request.PageNumber, request.PageSize);
        return ApiResponse<PagedResponse<DepartmentDto>>.Success(paged);
    }
}
