using AutoMapper;
using MediatR;
using Workora.Application.Features.Employees.DTOs;
using Workora.Application.Features.Employees.Queries;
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

    /// <summary>
    /// Initializes a new instance of the <see cref="ExportEmployeesQueryHandler"/> class.
    /// </summary>
    public ExportEmployeesQueryHandler(IEmployeeRepository employeeRepository, IMapper mapper)
    {
        _employeeRepository = employeeRepository;
        _mapper = mapper;
    }

    /// <inheritdoc />
    public async Task<ApiResponse<IReadOnlyList<EmployeeDto>>> Handle(ExportEmployeesQuery request, CancellationToken cancellationToken)
    {
        var employees = await _employeeRepository.GetExportListAsync(
            request.SearchTerm,
            request.DepartmentId,
            request.DesignationId,
            request.BranchId,
            request.Status,
            companyId: null,
            cancellationToken: cancellationToken);

        var dtos = _mapper.Map<IReadOnlyList<EmployeeDto>>(employees);
        return ApiResponse<IReadOnlyList<EmployeeDto>>.Success(dtos);
    }
}
