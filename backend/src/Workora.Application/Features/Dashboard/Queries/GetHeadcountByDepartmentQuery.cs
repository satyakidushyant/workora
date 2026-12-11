using MediatR;
using Workora.Application.Features.Dashboard.DTOs;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Dashboard.Queries;

/// <summary>
/// Query to get departmental headcount distribution for the dashboard charts.
/// </summary>
public record GetHeadcountByDepartmentQuery(Guid? CompanyId = null) : IRequest<ApiResponse<IReadOnlyList<DepartmentHeadcountDto>>>;
