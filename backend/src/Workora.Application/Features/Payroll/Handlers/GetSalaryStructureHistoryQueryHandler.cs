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
/// Handler for <see cref="GetSalaryStructureHistoryQuery"/>: every salary assignment of an employee, newest first.
/// </summary>
public class GetSalaryStructureHistoryQueryHandler : IRequestHandler<GetSalaryStructureHistoryQuery, ApiResponse<IReadOnlyList<EmployeeSalaryAssignmentDto>>>
{
    private readonly ISalaryStructureRepository _salaryStructureRepository;
    private readonly IMapper _mapper;
    private readonly IEntityIdResolver _ids;

    /// <summary>
    /// Initializes a new instance of the <see cref="GetSalaryStructureHistoryQueryHandler"/> class.
    /// </summary>
    public GetSalaryStructureHistoryQueryHandler(ISalaryStructureRepository salaryStructureRepository, IMapper mapper, IEntityIdResolver ids)
    {
        _ids = ids;
        _salaryStructureRepository = salaryStructureRepository;
        _mapper = mapper;
    }

    /// <inheritdoc />
    public async Task<ApiResponse<IReadOnlyList<EmployeeSalaryAssignmentDto>>> Handle(GetSalaryStructureHistoryQuery request, CancellationToken cancellationToken)
    {
        var assignments = await _salaryStructureRepository.GetAssignmentHistoryAsync(await _ids.IdOrNoMatchAsync<Employee>(request.EmployeeId, cancellationToken), cancellationToken);
        var dtos = assignments.Select(a => _mapper.Map<EmployeeSalaryAssignmentDto>(a) with { EmployeeId = request.EmployeeId }).ToList();
        return ApiResponse<IReadOnlyList<EmployeeSalaryAssignmentDto>>.Success(
            dtos, PayrollMessages.EmployeeSalaryStructureRevisionHistoryRetrieved);
    }
}
