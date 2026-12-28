using AutoMapper;
using MediatR;
using Workora.Application.Common.Interfaces;
using Workora.Application.Features.Employees.Common;
using Workora.Application.Features.Employees.DTOs;
using Workora.Application.Features.Employees.Queries;
using Workora.Domain.Interfaces;
using Workora.Shared.Constants.Messages;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Employees.Handlers;

/// <summary>
/// Handler for <see cref="GetEmployeeEmploymentHistoryQuery"/>.
/// </summary>
public class GetEmployeeEmploymentHistoryQueryHandler : IRequestHandler<GetEmployeeEmploymentHistoryQuery, ApiResponse<IReadOnlyList<EmploymentHistoryDto>>>
{
    private readonly IEmployeeRepository _employeeRepository;
    private readonly IMapper _mapper;
    private readonly IEntityIdResolver _ids;

    /// <summary>
    /// Initializes a new instance of the <see cref="GetEmployeeEmploymentHistoryQueryHandler"/> class.
    /// </summary>
    public GetEmployeeEmploymentHistoryQueryHandler(IEmployeeRepository employeeRepository, IMapper mapper, IEntityIdResolver ids)
    {
        _ids = ids;
        _employeeRepository = employeeRepository;
        _mapper = mapper;
    }

    /// <inheritdoc />
    public async Task<ApiResponse<IReadOnlyList<EmploymentHistoryDto>>> Handle(GetEmployeeEmploymentHistoryQuery request, CancellationToken cancellationToken)
    {
        var employee = await _employeeRepository.GetWithFullDetailsAsync(request.Id, cancellationToken);
        if (employee == null)
        {
            return ApiResponse<IReadOnlyList<EmploymentHistoryDto>>.Fail(EmployeeMessages.NotFound);
        }

        var rows = EmploymentHistoryUuids.NewestFirst(employee.EmploymentHistory);
        var dtos = _mapper.Map<IReadOnlyList<EmploymentHistoryDto>>(rows);
        await EmploymentHistoryUuids.FillAsync(_ids, rows, dtos, cancellationToken);
        return ApiResponse<IReadOnlyList<EmploymentHistoryDto>>.Success(dtos);
    }
}
