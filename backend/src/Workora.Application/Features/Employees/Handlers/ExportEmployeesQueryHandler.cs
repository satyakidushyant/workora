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
/// Handler for <see cref="ExportEmployeesQuery"/>.
/// </summary>
public class ExportEmployeesQueryHandler : IRequestHandler<ExportEmployeesQuery, ApiResponse<IReadOnlyList<EmployeeDto>>>
{
    private readonly IEmployeeRepository _employeeRepository;
    private readonly IMapper _mapper;
    private readonly IEntityIdResolver _ids;

    /// <summary>
    /// Initializes a new instance of the <see cref="ExportEmployeesQueryHandler"/> class.
    /// </summary>
    public ExportEmployeesQueryHandler(IEmployeeRepository employeeRepository, IMapper mapper, IEntityIdResolver ids)
    {
        _ids = ids;
        _employeeRepository = employeeRepository;
        _mapper = mapper;
    }

    /// <inheritdoc />
    public async Task<ApiResponse<IReadOnlyList<EmployeeDto>>> Handle(ExportEmployeesQuery request, CancellationToken cancellationToken)
    {
        var employees = await _employeeRepository.GetExportListAsync(
            request.SearchTerm,
            await _ids.FilterIdAsync<Department>(request.DepartmentId, cancellationToken),
            await _ids.FilterIdAsync<Designation>(request.DesignationId, cancellationToken),
            await _ids.FilterIdAsync<Branch>(request.BranchId, cancellationToken),
            request.Status,
            companyId: null,
            cancellationToken: cancellationToken);

        var dtos = await _mapper.Map<IReadOnlyList<EmployeeDto>>(employees).WithUuidsAsync(employees, _ids, cancellationToken);
        return ApiResponse<IReadOnlyList<EmployeeDto>>.Success(dtos);
    }
}
