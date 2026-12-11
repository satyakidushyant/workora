using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Workora.API.Filters;
using Workora.Application.Features.Dashboard.DTOs;
using Workora.Application.Features.Dashboard.Queries;
using Workora.Shared.Constants.Authorization;
using Workora.Shared.Responses;

namespace Workora.API.Controllers.v1;

/// <summary>
/// The employee dashboard (FR-AC.11): any signed-in user linked to an employee sees only their own figures, so it does not
/// need the dashboard.view permission of the organization dashboard.
/// </summary>
[ApiController]
[Route("api/v1/dashboard/me")]
[RequiresModule(ModuleCodes.Reports)]
[Authorize]
public class MyDashboardController : ControllerBase
{
    private readonly IMediator _mediator;

    /// <summary>Initializes a new instance of the <see cref="MyDashboardController"/> class.</summary>
    public MyDashboardController(IMediator mediator)
    {
        _mediator = mediator;
    }

    /// <summary>Gets the caller's latest payslip and their own requests still waiting for a decision.</summary>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The employee dashboard.</returns>
    [HttpGet]
    public async Task<ApiResponse<MyDashboardDto>> Get(CancellationToken cancellationToken = default)
        => await _mediator.Send(new GetMyDashboardQuery(), cancellationToken);

    /// <summary>
    /// Gets the people widgets: colleagues' birthdays and work anniversaries in the next 30 days, the next holidays, who is out today,
    /// the caller's latest leave requests and the current announcements. Works without an employee record (no own leave then).
    /// </summary>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The people widgets.</returns>
    [HttpGet("people")]
    public async Task<ApiResponse<MyPeopleDto>> GetPeople(CancellationToken cancellationToken = default)
        => await _mediator.Send(new GetMyPeopleQuery(), cancellationToken);
}
