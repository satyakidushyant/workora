using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Workora.API.Filters;
using Workora.Application.Features.ShiftRosters.Commands;
using Workora.Application.Features.ShiftRosters.DTOs;
using Workora.Application.Features.ShiftRosters.Queries;
using Workora.Shared.Constants.Authorization;
using Workora.Shared.Responses;

namespace Workora.API.Controllers.v1;

/// <summary>
/// Rotating shift rosters: a cycle of shifts and days off that employees follow from a start date.
/// </summary>
[ApiController]
[Route("api/v1/shift-rosters")]
[RequiresModule(ModuleCodes.Shifts)]
public class ShiftRostersController : ControllerBase
{
    private readonly IMediator _mediator;

    /// <summary>
    /// Initializes a new instance of the <see cref="ShiftRostersController"/> class.
    /// </summary>
    /// <param name="mediator">The mediator instance.</param>
    public ShiftRostersController(IMediator mediator)
    {
        _mediator = mediator;
    }

    #region Rosters
    /// <summary>
    /// Lists the active company's rosters with their cycle and how many employees are on each.
    /// </summary>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The rosters, by name.</returns>
    [HttpGet]
    [Authorize(Policy = PolicyNames.Shifts.View)]
    public async Task<ApiResponse<List<ShiftRosterDto>>> GetRosters(CancellationToken cancellationToken = default)
        => await _mediator.Send(new GetShiftRostersQuery(), cancellationToken);

    /// <summary>
    /// Gets one roster with its cycle.
    /// </summary>
    /// <param name="uuid">The roster.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The roster.</returns>
    [HttpGet("{uuid:guid}")]
    [Authorize(Policy = PolicyNames.Shifts.View)]
    public async Task<ApiResponse<ShiftRosterDto>> GetRoster(Guid uuid, CancellationToken cancellationToken = default)
        => await _mediator.Send(new GetShiftRosterQuery(uuid), cancellationToken);

    /// <summary>
    /// Creates a roster: a shift (or a day off) for each day of a cycle of 1 to 56 days.
    /// </summary>
    /// <param name="body">The name, description and the shift of each cycle day.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The new roster.</returns>
    [HttpPost]
    [Authorize(Policy = PolicyNames.Shifts.Manage)]
    public async Task<ApiResponse<ShiftRosterDto>> CreateRoster([FromBody] ShiftRosterRequest body, CancellationToken cancellationToken = default)
        => await _mediator.Send(new CreateShiftRosterCommand(body.Name, body.Description, body.Days), cancellationToken);

    /// <summary>
    /// Changes a roster. Its days cannot change while anyone is on it; the name and description always can.
    /// </summary>
    /// <param name="uuid">The roster.</param>
    /// <param name="body">The name, description and the shift of each cycle day.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The changed roster.</returns>
    [HttpPut("{uuid:guid}")]
    [Authorize(Policy = PolicyNames.Shifts.Manage)]
    public async Task<ApiResponse<ShiftRosterDto>> UpdateRoster(Guid uuid, [FromBody] ShiftRosterRequest body, CancellationToken cancellationToken = default)
        => await _mediator.Send(new UpdateShiftRosterCommand(uuid, body.Name, body.Description, body.Days), cancellationToken);

    /// <summary>
    /// Deletes a roster nobody is on.
    /// </summary>
    /// <param name="uuid">The roster.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>A confirmation response.</returns>
    [HttpDelete("{uuid:guid}")]
    [Authorize(Policy = PolicyNames.Shifts.Manage)]
    public async Task<ApiResponse<bool>> DeleteRoster(Guid uuid, CancellationToken cancellationToken = default)
        => await _mediator.Send(new DeleteShiftRosterCommand(uuid), cancellationToken);

    #endregion

    #region Employees on a roster
    /// <summary>
    /// Puts employees on a roster from a start date; their shifts are written out 90 days ahead. All of them or none.
    /// </summary>
    /// <param name="uuid">The roster.</param>
    /// <param name="body">The employees, the start date and the cycle day (from 1) worked on it.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>How many were put on it and the last day filled.</returns>
    [HttpPost("{uuid:guid}/assign")]
    [Authorize(Policy = PolicyNames.Shifts.Manage)]
    public async Task<ApiResponse<RosterAssignResultDto>> Assign(Guid uuid, [FromBody] AssignShiftRosterRequest body, CancellationToken cancellationToken = default)
        => await _mediator.Send(new AssignShiftRosterCommand(uuid, body.EmployeeIds, body.StartDate, body.StartDay), cancellationToken);

    /// <summary>
    /// Lists the employees on a roster today or later.
    /// </summary>
    /// <param name="uuid">The roster.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The employees, by name.</returns>
    [HttpGet("{uuid:guid}/employees")]
    [Authorize(Policy = PolicyNames.Shifts.View)]
    public async Task<ApiResponse<List<RosterEmployeeDto>>> GetEmployees(Guid uuid, CancellationToken cancellationToken = default)
        => await _mediator.Send(new GetShiftRosterEmployeesQuery(uuid), cancellationToken);

    /// <summary>
    /// Ends an employee's roster after a day; ending it the day before it starts cancels it.
    /// </summary>
    /// <param name="id">The employee's roster assignment.</param>
    /// <param name="body">The last day on the roster.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The updated assignment.</returns>
    [HttpPost("assignments/{id:guid}/end")]
    [Authorize(Policy = PolicyNames.Shifts.Manage)]
    public async Task<ApiResponse<RosterEmployeeDto>> EndAssignment(Guid id, [FromBody] EndEmployeeRosterRequest body, CancellationToken cancellationToken = default)
        => await _mediator.Send(new EndEmployeeRosterCommand(id, body.EndDate), cancellationToken);

    #endregion
}
