using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MediatR;
using Workora.API.Filters;
using Workora.Application.Features.ShiftRosters.DTOs;
using Workora.Application.Features.ShiftRosters.Queries;
using Workora.Application.Features.Shifts.Commands;
using Workora.Application.Features.Shifts.DTOs;
using Workora.Application.Features.Shifts.Queries;
using Workora.Shared.Constants.Authorization;
using Workora.Shared.Responses;

namespace Workora.API.Controllers.v1;

/// <summary>
/// Controller for managing work shifts and employee scheduling.
/// </summary>
[ApiController]
[Route("api/v1/shifts")]
[RequiresModule(ModuleCodes.Shifts)]
public class ShiftsController : ControllerBase
{
    private readonly IMediator _mediator;

    /// <summary>
    /// Initializes a new instance of the <see cref="ShiftsController"/> class.
    /// </summary>
    /// <param name="mediator">The mediator instance.</param>
    public ShiftsController(IMediator mediator)
    {
        _mediator = mediator;
    }

    #region Shifts
    /// <summary>
    /// Gets a paginated list of configured shifts.
    /// </summary>
    /// <param name="query">The search and pagination query.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>A paginated list of shifts.</returns>
    [HttpGet]
    [Authorize(Policy = PolicyNames.Shifts.View)]
    public async Task<ApiResponse<PagedResponse<ShiftDto>>> GetShifts([FromQuery] GetShiftsListQuery query, CancellationToken cancellationToken = default)
        => await _mediator.Send(query, cancellationToken);

    /// <summary>
    /// Gets details for a single shift.
    /// </summary>
    /// <param name="id">The shift ID.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The shift details.</returns>
    [HttpGet("{id:guid}")]
    [Authorize(Policy = PolicyNames.Shifts.View)]
    public async Task<ApiResponse<ShiftDto>> GetShiftById(Guid id, CancellationToken cancellationToken = default)
        => await _mediator.Send(new GetShiftByIdQuery(id), cancellationToken);

    /// <summary>
    /// Creates a new shift definition.
    /// </summary>
    /// <param name="command">The create shift command payload.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The newly created shift.</returns>
    [HttpPost]
    [Authorize(Policy = PolicyNames.Shifts.Manage)]
    public async Task<ApiResponse<ShiftDto>> CreateShift([FromBody] CreateShiftCommand command, CancellationToken cancellationToken = default)
        => await _mediator.Send(command, cancellationToken);

    /// <summary>
    /// Updates an existing shift definition.
    /// </summary>
    /// <param name="id">The shift ID.</param>
    /// <param name="command">The update shift command payload.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The updated shift.</returns>
    [HttpPut("{id:guid}")]
    [Authorize(Policy = PolicyNames.Shifts.Manage)]
    public async Task<ApiResponse<ShiftDto>> UpdateShift(Guid id, [FromBody] UpdateShiftCommand command, CancellationToken cancellationToken = default)
        => await _mediator.Send(command with { Id = id }, cancellationToken);

    /// <summary>
    /// Deletes a shift.
    /// </summary>
    /// <param name="id">The shift ID.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>A confirmation response.</returns>
    [HttpDelete("{id:guid}")]
    [Authorize(Policy = PolicyNames.Shifts.Manage)]
    public async Task<ApiResponse<bool>> DeleteShift(Guid id, CancellationToken cancellationToken = default)
        => await _mediator.Send(new DeleteShiftCommand(id), cancellationToken);

    /// <summary>
    /// Assigns a shift to an employee.
    /// </summary>
    /// <param name="command">The shift assignment command payload.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>A confirmation response.</returns>
    [HttpPost("assign")]
    [Authorize(Policy = PolicyNames.Shifts.Manage)]
    public async Task<ApiResponse<bool>> AssignShift([FromBody] AssignShiftCommand command, CancellationToken cancellationToken = default)
        => await _mediator.Send(command, cancellationToken);

    /// <summary>
    /// Unassigns / ends an active shift assignment for an employee.
    /// </summary>
    /// <param name="command">The unassign shift command payload.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>A confirmation response.</returns>
    [HttpPost("unassign")]
    [Authorize(Policy = PolicyNames.Shifts.Manage)]
    public async Task<ApiResponse<bool>> UnassignShift([FromBody] UnassignShiftCommand command, CancellationToken cancellationToken = default)
        => await _mediator.Send(command, cancellationToken);

    /// <summary>
    /// Retrieves monthly shift roster for company workforce.
    /// </summary>
    /// <param name="month">Target month.</param>
    /// <param name="year">Target year.</param>
    /// <param name="companyId">Company identifier.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>List of employee shift roster entries.</returns>
    [HttpGet("roster")]
    [Authorize(Policy = PolicyNames.Shifts.View)]
    public async Task<ApiResponse<IReadOnlyList<EmployeeRosterDto>>> GetRoster([FromQuery] int month, [FromQuery] int year, [FromQuery] Guid? companyId = null, CancellationToken cancellationToken = default)
        => await _mediator.Send(new GetMonthlyShiftRosterQuery(companyId, month, year), cancellationToken);

    /// <summary>
    /// The month as a grid: each current employee's shift, day off or nothing on each day, with company holidays.
    /// </summary>
    /// <param name="month">Target month.</param>
    /// <param name="year">Target year.</param>
    /// <param name="departmentId">Only this department, when given.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The days of the month and one row per employee, by name.</returns>
    [HttpGet("roster/grid")]
    [Authorize(Policy = PolicyNames.Shifts.View)]
    public async Task<ApiResponse<RosterGridDto>> GetRosterGrid([FromQuery] int month, [FromQuery] int year, [FromQuery] Guid? departmentId = null, CancellationToken cancellationToken = default)
        => await _mediator.Send(new GetRosterGridQuery(month, year, departmentId), cancellationToken);

    /// <summary>
    /// Assigns rotational shift roster to multiple employees.
    /// </summary>
    /// <param name="command">Rotational roster command payload.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>Confirmation boolean.</returns>
    [HttpPost("roster/assign")]
    [Authorize(Policy = PolicyNames.Shifts.Manage)]
    public async Task<ApiResponse<bool>> AssignRotationalRoster([FromBody] AssignRotationalRosterCommand command, CancellationToken cancellationToken = default)
        => await _mediator.Send(command, cancellationToken);

    /// <summary>
    /// Swaps shift assignments between two employees.
    /// </summary>
    /// <param name="command">Shift swap payload.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>Confirmation boolean.</returns>
    [HttpPost("roster/swap")]
    [Authorize(Policy = PolicyNames.Shifts.Manage)]
    public async Task<ApiResponse<bool>> SwapRoster([FromBody] SwapEmployeeShiftsCommand command, CancellationToken cancellationToken = default)
        => await _mediator.Send(command, cancellationToken);

    #endregion
}
