using AutoMapper;
using MediatR;
using Workora.Application.Common.Identifiers;
using Workora.Application.Common.Interfaces;
using Workora.Application.Features.Employees.Common;
using Workora.Application.Features.Employees.DTOs;
using Workora.Application.Features.Employees.Queries;
using Workora.Domain.Entities;
using Workora.Domain.Interfaces;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Employees.Handlers;

/// <summary>
/// Handler for <see cref="GetEmployeesListQuery"/>.
/// </summary>
public class GetEmployeesListQueryHandler : IRequestHandler<GetEmployeesListQuery, ApiResponse<PagedResponse<EmployeeDto>>>
{
    private readonly IEmployeeRepository _employeeRepository;
    private readonly ITenantContext _tenantContext;
    private readonly IMapper _mapper;
    private readonly IEntityIdResolver _ids;

    /// <summary>
    /// Initializes a new instance of the <see cref="GetEmployeesListQueryHandler"/> class.
    /// </summary>
    public GetEmployeesListQueryHandler(
        IEmployeeRepository employeeRepository,
        ITenantContext tenantContext,
        IMapper mapper,
        IEntityIdResolver ids)
    {
        _ids = ids;
        _employeeRepository = employeeRepository;
        _tenantContext = tenantContext;
        _mapper = mapper;
    }

    /// <inheritdoc />
    public async Task<ApiResponse<PagedResponse<EmployeeDto>>> Handle(GetEmployeesListQuery request, CancellationToken cancellationToken)
    {
        var targetCompanyId = _tenantContext.ResolveCompanyId(await _ids.FilterIdAsync<Company>(request.CompanyId, cancellationToken));
        var departmentId = await _ids.FilterIdAsync<Department>(request.DepartmentId, cancellationToken);
        var designationId = await _ids.FilterIdAsync<Designation>(request.DesignationId, cancellationToken);
        var branchId = await _ids.FilterIdAsync<Branch>(request.BranchId, cancellationToken);

        var employees = await _employeeRepository.GetPagedListAsync(
            request.PageNumber,
            request.PageSize,
            request.SearchTerm,
            departmentId,
            designationId,
            branchId,
            request.Status,
            targetCompanyId,
            cancellationToken);

        var totalCount = await _employeeRepository.GetCountAsync(
            request.SearchTerm,
            departmentId,
            designationId,
            branchId,
            request.Status,
            targetCompanyId,
            cancellationToken);

        var dtos = await _mapper.Map<IReadOnlyList<EmployeeDto>>(employees).WithUuidsAsync(employees, _ids, cancellationToken);
        var paged = new PagedResponse<EmployeeDto>(dtos, totalCount, request.PageNumber, request.PageSize);

        return ApiResponse<PagedResponse<EmployeeDto>>.Success(paged);
    }
}
