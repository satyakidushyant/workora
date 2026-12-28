using AutoMapper;
using MediatR;
using Workora.Application.Common.Identifiers;
using Workora.Application.Common.Interfaces;
using Workora.Application.Features.Employees.Common;
using Workora.Application.Features.Employees.DTOs;
using Workora.Application.Features.Employees.Queries;
using Workora.Domain.Entities;
using Workora.Domain.Interfaces;
using Workora.Shared.Constants.Messages;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Employees.Handlers;

/// <summary>
/// Handler for <see cref="GetEmployeeByIdQuery"/>.
/// </summary>
public class GetEmployeeByIdQueryHandler : IRequestHandler<GetEmployeeByIdQuery, ApiResponse<EmployeeDetailDto>>
{
    private readonly IEmployeeRepository _employeeRepository;
    private readonly IMapper _mapper;
    private readonly IEntityIdResolver _ids;

    /// <summary>
    /// Initializes a new instance of the <see cref="GetEmployeeByIdQueryHandler"/> class.
    /// </summary>
    public GetEmployeeByIdQueryHandler(IEmployeeRepository employeeRepository, IMapper mapper, IEntityIdResolver ids)
    {
        _ids = ids;
        _employeeRepository = employeeRepository;
        _mapper = mapper;
    }

    /// <inheritdoc />
    public async Task<ApiResponse<EmployeeDetailDto>> Handle(GetEmployeeByIdQuery request, CancellationToken cancellationToken)
    {
        var employee = await _employeeRepository.GetWithFullDetailsAsync(request.Id, cancellationToken);
        if (employee == null)
        {
            return ApiResponse<EmployeeDetailDto>.Fail(EmployeeMessages.NotFound);
        }

        var dto = await _mapper.Map<EmployeeDetailDto>(employee).WithUuidsAsync(employee, _ids, cancellationToken);
        await EmploymentHistoryUuids.FillAsync(_ids, EmploymentHistoryUuids.NewestFirst(employee.EmploymentHistory), dto.EmploymentHistory, cancellationToken);
        return ApiResponse<EmployeeDetailDto>.Success(dto);
    }
}
