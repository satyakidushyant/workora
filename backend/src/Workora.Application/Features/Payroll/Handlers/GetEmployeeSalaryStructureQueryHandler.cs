using AutoMapper;
using MediatR;
using Workora.Application.Common.Identifiers;
using Workora.Application.Common.Interfaces;
using Workora.Application.Features.Payroll.DTOs;
using Workora.Application.Features.Payroll.Queries;
using Workora.Domain.Entities;
using Workora.Domain.Interfaces;
using Workora.Shared.Constants.Messages;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Payroll.Handlers;

/// <summary>
/// Handler for <see cref="GetEmployeeSalaryStructureQuery"/>.
/// </summary>
public class GetEmployeeSalaryStructureQueryHandler : IRequestHandler<GetEmployeeSalaryStructureQuery, ApiResponse<EmployeeSalaryAssignmentDto>>
{
    private readonly ISalaryStructureRepository _salaryStructureRepository;
    private readonly IMapper _mapper;
    private readonly IEntityIdResolver _ids;

    /// <summary>
    /// Initializes a new instance of the <see cref="GetEmployeeSalaryStructureQueryHandler"/> class.
    /// </summary>
    public GetEmployeeSalaryStructureQueryHandler(ISalaryStructureRepository salaryStructureRepository, IMapper mapper, IEntityIdResolver ids)
    {
        _ids = ids;
        _salaryStructureRepository = salaryStructureRepository;
        _mapper = mapper;
    }

    /// <inheritdoc />
    public async Task<ApiResponse<EmployeeSalaryAssignmentDto>> Handle(GetEmployeeSalaryStructureQuery request, CancellationToken cancellationToken)
    {
        var assignment = await _salaryStructureRepository.GetActiveEmployeeAssignmentAsync(await _ids.IdOrNoMatchAsync<Employee>(request.EmployeeId, cancellationToken), null, cancellationToken);
        if (assignment == null)
        {
            return ApiResponse<EmployeeSalaryAssignmentDto>.Fail(PayrollMessages.SalaryStructureNotAssigned);
        }

        var dto = _mapper.Map<EmployeeSalaryAssignmentDto>(assignment) with { EmployeeId = request.EmployeeId };
        return ApiResponse<EmployeeSalaryAssignmentDto>.Success(dto);
    }
}
