using MediatR;
using Workora.Application.Features.Employees.DTOs;
using Workora.Application.Features.Employees.Queries;
using Workora.Domain.Interfaces;
using Workora.Shared.Constants.Messages;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Employees.Handlers;

/// <summary>
/// Handler for <see cref="GetEmployeeOrgChartQuery"/>.
/// </summary>
public class GetEmployeeOrgChartQueryHandler : IRequestHandler<GetEmployeeOrgChartQuery, ApiResponse<OrgChartNodeDto>>
{
    private readonly IEmployeeRepository _employeeRepository;

    /// <summary>
    /// Initializes a new instance of the <see cref="GetEmployeeOrgChartQueryHandler"/> class.
    /// </summary>
    public GetEmployeeOrgChartQueryHandler(IEmployeeRepository employeeRepository)
    {
        _employeeRepository = employeeRepository;
    }

    /// <inheritdoc />
    public async Task<ApiResponse<OrgChartNodeDto>> Handle(GetEmployeeOrgChartQuery request, CancellationToken cancellationToken)
    {
        var employee = await _employeeRepository.GetWithFullDetailsAsync(request.Id, cancellationToken);
        if (employee == null)
        {
            return ApiResponse<OrgChartNodeDto>.Fail(EmployeeMessages.NotFound);
        }

        var directReports = await _employeeRepository.GetDirectReportsAsync(employee.Id, cancellationToken);

        var directReportsNodes = directReports.Select(dr => new OrgChartNodeDto(
            dr.Uuid,
            dr.EmployeeCode,
            $"{dr.FirstName} {dr.LastName}".Trim(),
            dr.Designation?.Title,
            dr.Department?.Name,
            employee.Uuid,
            new List<OrgChartNodeDto>()
        )).ToList();

        var rootNode = new OrgChartNodeDto(
            employee.Uuid,
            employee.EmployeeCode,
            $"{employee.FirstName} {employee.LastName}".Trim(),
            employee.Designation?.Title,
            employee.Department?.Name,
            employee.Manager?.Uuid,
            directReportsNodes
        );

        return ApiResponse<OrgChartNodeDto>.Success(rootNode);
    }
}
