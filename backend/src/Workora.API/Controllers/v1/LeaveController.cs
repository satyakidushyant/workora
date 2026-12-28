using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MediatR;
using Workora.API.Filters;
using Workora.Application.Features.Leave.Commands;
using Workora.Application.Features.Leave.DTOs;
using Workora.Application.Features.Leave.Queries;
using Workora.Shared.Constants.Authorization;
using Workora.Shared.Responses;

namespace Workora.API.Controllers.v1;

/// <summary>
/// Controller for leave applications, balances, approvals, policy types, and team calendars.
/// </summary>
[ApiController]
[Route("api/v1/leave")]
[RequiresModule(ModuleCodes.LeaveManagement)]
public class LeaveController : ControllerBase
{
    private readonly IMediator _mediator;

    /// <summary>
    /// Initializes a new instance of the <see cref="LeaveController"/> class.
    /// </summary>
    /// <param name="mediator">The mediator instance.</param>
    public LeaveController(IMediator mediator)
    {
        _mediator = mediator;
    }

    #region Leave requests
    /// <summary>
    /// Submits a new leave request application.
    /// </summary>
    /// <param name="command">The leave application command payload.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The created leave request.</returns>
    [HttpPost("requests")]
    [Authorize(Policy = PolicyNames.Leave.Apply)]
    public async Task<ApiResponse<LeaveRequestDto>> ApplyLeave([FromBody] ApplyLeaveCommand command, CancellationToken cancellationToken = default)
        => await _mediator.Send(command, cancellationToken);

    /// <summary>
    /// Gets a paginated list of leave requests with filters.
    /// </summary>
    /// <param name="query">Filter parameters.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>A paginated list of leave requests.</returns>
    [HttpGet("requests")]
    [Authorize(Policy = PolicyNames.Leave.View)]
    public async Task<ApiResponse<PagedResponse<LeaveRequestDto>>> GetLeaveRequests([FromQuery] GetLeaveRequestsListQuery query, CancellationToken cancellationToken = default)
        => await _mediator.Send(query, cancellationToken);

    /// <summary>
    /// Gets the caller's own leave requests.
    /// </summary>
    /// <param name="query">Paging and status filter.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>A paginated list of the caller's leave requests.</returns>
    [HttpGet("requests/mine")]
    [Authorize(Policy = PolicyNames.Leave.Apply)]
    public async Task<ApiResponse<PagedResponse<LeaveRequestDto>>> GetMyLeaveRequests([FromQuery] GetMyLeaveRequestsQuery query, CancellationToken cancellationToken = default)
        => await _mediator.Send(query, cancellationToken);

    /// <summary>
    /// Approves a pending leave request.
    /// </summary>
    /// <param name="id">The leave request ID.</param>
    /// <param name="command">Optional approval command.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The updated leave request.</returns>
    [HttpPatch("requests/{id:guid}/approve")]
    [Authorize(Policy = PolicyNames.Leave.Approve)]
    public async Task<ApiResponse<LeaveRequestDto>> ApproveLeave(Guid id, [FromBody] ApproveLeaveCommand? command, CancellationToken cancellationToken = default)
        => await _mediator.Send((command ?? new ApproveLeaveCommand(id, null)) with { Id = id }, cancellationToken);

    /// <summary>
    /// Rejects a pending leave request.
    /// </summary>
    /// <param name="id">The leave request ID.</param>
    /// <param name="command">Optional rejection command.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The updated leave request.</returns>
    [HttpPatch("requests/{id:guid}/reject")]
    [Authorize(Policy = PolicyNames.Leave.Approve)]
    public async Task<ApiResponse<LeaveRequestDto>> RejectLeave(Guid id, [FromBody] RejectLeaveCommand? command, CancellationToken cancellationToken = default)
        => await _mediator.Send((command ?? new RejectLeaveCommand(id, null)) with { Id = id }, cancellationToken);

    /// <summary>
    /// Cancels a leave request.
    /// </summary>
    /// <param name="id">The leave request ID.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The updated leave request.</returns>
    [HttpPatch("requests/{id:guid}/cancel")]
    [Authorize(Policy = PolicyNames.Leave.Apply)]
    public async Task<ApiResponse<LeaveRequestDto>> CancelLeave(Guid id, CancellationToken cancellationToken = default)
        => await _mediator.Send(new CancelLeaveCommand(id), cancellationToken);

    #endregion

    #region Leave balances
    /// <summary>
    /// Gets an employee's annual leave balance quotas.
    /// </summary>
    /// <param name="employeeId">The employee ID.</param>
    /// <param name="year">The leave year (the year it starts in); 0 for the one <paramref name="date"/> falls in.</param>
    /// <param name="date">A day whose leave year to show; today when left out.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>A list of balances by leave type.</returns>
    [HttpGet("balances/{employeeId:guid}")]
    [Authorize(Policy = PolicyNames.Leave.View)]
    public async Task<ApiResponse<IReadOnlyList<LeaveBalanceDto>>> GetLeaveBalances(Guid employeeId, [FromQuery] int year = 0, [FromQuery] DateOnly? date = null, CancellationToken cancellationToken = default)
        => await _mediator.Send(new GetLeaveBalancesQuery(employeeId, year, date), cancellationToken);

    /// <summary>
    /// Sets an employee's allocated days for a leave type and year.
    /// </summary>
    /// <param name="employeeId">The employee ID.</param>
    /// <param name="leaveTypeId">The leave type ID.</param>
    /// <param name="command">The allocation payload.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The saved balance.</returns>
    [HttpPut("balances/{employeeId:guid}/{leaveTypeId:guid}")]
    [Authorize(Policy = PolicyNames.Leave.Manage)]
    public async Task<ApiResponse<LeaveBalanceDto>> SetLeaveAllocation(Guid employeeId, Guid leaveTypeId, [FromBody] SetLeaveAllocationCommand command, CancellationToken cancellationToken = default)
        => await _mediator.Send(command with { EmployeeId = employeeId, LeaveTypeId = leaveTypeId }, cancellationToken);

    /// <summary>
    /// Gets the current caller's personal leave balance quotas for a leave year.
    /// </summary>
    /// <param name="year">The leave year (the year it starts in); 0 for the one <paramref name="date"/> falls in.</param>
    /// <param name="date">A day whose leave year to show; today when left out.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>A list of caller's balances by leave type.</returns>
    [HttpGet("balances/me")]
    [Authorize]
    public async Task<ApiResponse<IReadOnlyList<LeaveBalanceDto>>> GetMyLeaveBalances([FromQuery] int year = 0, [FromQuery] DateOnly? date = null, CancellationToken cancellationToken = default)
        => await _mediator.Send(new GetMyLeaveBalancesQuery(year, date), cancellationToken);

    #endregion

    #region Leave types
    /// <summary>
    /// Gets all configured leave types.
    /// </summary>
    /// <param name="companyId">Optional company identifier.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>A list of leave types.</returns>
    [HttpGet("types")]
    [Authorize(Policy = PolicyNames.Leave.View)]
    public async Task<ApiResponse<IReadOnlyList<LeaveTypeDto>>> GetLeaveTypes([FromQuery] Guid? companyId = null, CancellationToken cancellationToken = default)
        => await _mediator.Send(new GetLeaveTypesListQuery(companyId), cancellationToken);

    /// <summary>
    /// Creates a new leave type policy.
    /// </summary>
    /// <param name="command">The leave type creation command payload.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The created leave type.</returns>
    [HttpPost("types")]
    [Authorize(Policy = PolicyNames.Leave.Manage)]
    public async Task<ApiResponse<LeaveTypeDto>> CreateLeaveType([FromBody] CreateLeaveTypeCommand command, CancellationToken cancellationToken = default)
        => await _mediator.Send(command, cancellationToken);

    /// <summary>
    /// Updates an existing leave type policy.
    /// </summary>
    /// <param name="id">The leave type ID.</param>
    /// <param name="command">The update leave type command payload.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The updated leave type.</returns>
    [HttpPut("types/{id:guid}")]
    [Authorize(Policy = PolicyNames.Leave.Manage)]
    public async Task<ApiResponse<LeaveTypeDto>> UpdateLeaveType(Guid id, [FromBody] UpdateLeaveTypeCommand command, CancellationToken cancellationToken = default)
        => await _mediator.Send(command with { Id = id }, cancellationToken);

    /// <summary>
    /// Credits the active company's monthly leave and carries unused days into this year now (the same run happens daily).
    /// </summary>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>How many balances were credited and carried forward.</returns>
    [HttpPost("accrual/run")]
    [Authorize(Policy = PolicyNames.Leave.Manage)]
    public async Task<ApiResponse<LeaveAccrualResultDto>> RunAccrual(CancellationToken cancellationToken = default)
        => await _mediator.Send(new RunLeaveAccrualCommand(), cancellationToken);

    #endregion

    #region Leave calendar
    /// <summary>
    /// Retrieves approved leave schedule across employees for calendar display.
    /// </summary>
    /// <param name="startDate">First day of the range.</param>
    /// <param name="endDate">Last day of the range.</param>
    /// <param name="departmentId">Only this department.</param>
    /// <param name="includePending">Also show requests not yet approved.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>A list of calendar leave events.</returns>
    [HttpGet("calendar")]
    [Authorize(Policy = PolicyNames.Leave.View)]
    public async Task<ApiResponse<IReadOnlyList<LeaveCalendarItemDto>>> GetLeaveCalendar([FromQuery] DateOnly startDate, [FromQuery] DateOnly endDate, [FromQuery] Guid? departmentId = null, [FromQuery] bool includePending = false, CancellationToken cancellationToken = default)
        => await _mediator.Send(new GetLeaveCalendarQuery(startDate, endDate, departmentId, includePending), cancellationToken);

    #endregion
}
