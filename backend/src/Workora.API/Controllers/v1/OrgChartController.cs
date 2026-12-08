using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MediatR;
using Workora.API.Filters;
using Workora.Application.Features.OrgChart.DTOs;
using Workora.Application.Features.OrgChart.Queries;
using Workora.Shared.Constants.Authorization;
using Workora.Shared.Responses;

namespace Workora.API.Controllers.v1;

/// <summary>
/// The organization chart (FR-08.3): who reports to whom and the department tree of the active company, or of every company for a
/// TenantAdmin. For holders of <c>employees.view</c>.
/// </summary>
[ApiController]
[Route("api/v1/org-chart")]
[RequiresModule(ModuleCodes.Employee)]
[Authorize(Policy = PolicyNames.Employees.View)]
public class OrgChartController : ControllerBase
{
    private readonly IMediator _mediator;

    /// <summary>
    /// Initializes a new instance of the <see cref="OrgChartController"/> class.
    /// </summary>
    /// <param name="mediator">The mediator instance.</param>
    public OrgChartController(IMediator mediator)
    {
        _mediator = mediator;
    }

    #region OrgChart

    /// <summary>
    /// Gets the people who have not left and the departments, each with its place in the tree, team size and headcount.
    /// </summary>
    /// <param name="allCompanies">Every company of the organization (TenantAdmin only) instead of the active one.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The chart.</returns>
    [HttpGet]
    public async Task<ApiResponse<OrgChartDto>> Get([FromQuery] bool allCompanies = false, CancellationToken cancellationToken = default)
        => await _mediator.Send(new GetOrgChartQuery(allCompanies), cancellationToken);

    #endregion
}
