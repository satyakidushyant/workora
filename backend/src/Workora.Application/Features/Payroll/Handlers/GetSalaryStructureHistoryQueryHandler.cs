using AutoMapper;
using MediatR;
using Workora.Application.Features.Payroll.DTOs;
using Workora.Application.Features.Payroll.Queries;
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

    /// <summary>
    /// Initializes a new instance of the <see cref="GetSalaryStructureHistoryQueryHandler"/> class.
    /// </summary>
    public GetSalaryStructureHistoryQueryHandler(ISalaryStructureRepository salaryStructureRepository, IMapper mapper)
    {
        _salaryStructureRepository = salaryStructureRepository;
        _mapper = mapper;
    }

    /// <inheritdoc />
    public async Task<ApiResponse<IReadOnlyList<EmployeeSalaryAssignmentDto>>> Handle(GetSalaryStructureHistoryQuery request, CancellationToken cancellationToken)
    {
        var assignments = await _salaryStructureRepository.GetAssignmentHistoryAsync(request.EmployeeId, cancellationToken);
        var dtos = _mapper.Map<List<EmployeeSalaryAssignmentDto>>(assignments);
        return ApiResponse<IReadOnlyList<EmployeeSalaryAssignmentDto>>.Success(
            dtos, PayrollMessages.EmployeeSalaryStructureRevisionHistoryRetrieved);
    }
}
