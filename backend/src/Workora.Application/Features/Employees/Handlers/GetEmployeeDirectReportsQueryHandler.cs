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
/// Handler for <see cref="GetEmployeeDirectReportsQuery"/>.
/// </summary>
public class GetEmployeeDirectReportsQueryHandler : IRequestHandler<GetEmployeeDirectReportsQuery, ApiResponse<IReadOnlyList<EmployeeDto>>>
{
    private readonly IEmployeeRepository _employeeRepository;
    private readonly IMapper _mapper;
    private readonly IEntityIdResolver _ids;

    /// <summary>
    /// Initializes a new instance of the <see cref="GetEmployeeDirectReportsQueryHandler"/> class.
    /// </summary>
    public GetEmployeeDirectReportsQueryHandler(IEmployeeRepository employeeRepository, IMapper mapper, IEntityIdResolver ids)
    {
        _ids = ids;
        _employeeRepository = employeeRepository;
        _mapper = mapper;
    }

    /// <inheritdoc />
    public async Task<ApiResponse<IReadOnlyList<EmployeeDto>>> Handle(GetEmployeeDirectReportsQuery request, CancellationToken cancellationToken)
    {
        var reports = await _employeeRepository.GetDirectReportsAsync(await _ids.IdOrNoMatchAsync<Employee>(request.Id, cancellationToken), cancellationToken);
        var dtos = await _mapper.Map<IReadOnlyList<EmployeeDto>>(reports).WithUuidsAsync(reports, _ids, cancellationToken);
        return ApiResponse<IReadOnlyList<EmployeeDto>>.Success(dtos);
    }
}
