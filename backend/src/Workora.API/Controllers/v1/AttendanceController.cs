using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MediatR;
using Workora.API.Filters;
using Workora.Application.Features.Attendance.Commands;
using Workora.Application.Features.Attendance.DTOs;
using Workora.Application.Features.Attendance.Queries;
using Workora.Shared.Constants.Authorization;
using Workora.Shared.Responses;

namespace Workora.API.Controllers.v1;

/// <summary>
/// Controller for employee check-in/out, attendance history, corrections, and biometric sync.
/// </summary>
[ApiController]
[Route("api/v1/attendance")]
[RequiresModule(ModuleCodes.Attendance)]
public class AttendanceController : ControllerBase
{
    private readonly IMediator _mediator;

    /// <summary>
    /// Initializes a new instance of the <see cref="AttendanceController"/> class.
    /// </summary>
    /// <param name="mediator">The mediator instance.</param>
    public AttendanceController(IMediator mediator)
    {
        _mediator = mediator;
    }

    #region Attendance
    /// <summary>
    /// Registers the current employee's check-in timestamp for today.
    /// </summary>
    /// <param name="command">Optional check-in command parameters.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The created/updated attendance record.</returns>
    [HttpPost("check-in")]
    [Authorize(Policy = PolicyNames.Attendance.Self)]
    public async Task<ApiResponse<AttendanceRecordDto>> CheckIn([FromBody] CheckInCommand? command, CancellationToken cancellationToken = default)
        => await _mediator.Send(command ?? new CheckInCommand(null), cancellationToken);

    /// <summary>
    /// Registers the current employee's check-out timestamp for today.
    /// </summary>
    /// <param name="command">Optional check-out command parameters.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The updated attendance record.</returns>
    [HttpPost("check-out")]
    [Authorize(Policy = PolicyNames.Attendance.Self)]
    public async Task<ApiResponse<AttendanceRecordDto>> CheckOut([FromBody] CheckOutCommand? command, CancellationToken cancellationToken = default)
        => await _mediator.Send(command ?? new CheckOutCommand(null), cancellationToken);

    /// <summary>
    /// Gets today's check-in / check-out status for the current employee.
    /// </summary>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>Today's attendance record or null if not yet checked in.</returns>
    [HttpGet("today")]
    [Authorize(Policy = PolicyNames.Attendance.Self)]
    public async Task<ApiResponse<AttendanceRecordDto?>> GetTodayStatus(CancellationToken cancellationToken = default)
        => await _mediator.Send(new GetTodayAttendanceStatusQuery(), cancellationToken);

    /// <summary>
    /// Gets the caller's own attendance records in a date range.
    /// </summary>
    /// <param name="startDate">First day.</param>
    /// <param name="endDate">Last day.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The caller's records, newest first.</returns>
    [HttpGet("me")]
    [Authorize(Policy = PolicyNames.Attendance.Self)]
    public async Task<ApiResponse<IReadOnlyList<AttendanceRecordDto>>> GetMyAttendance([FromQuery] DateOnly startDate, [FromQuery] DateOnly endDate, CancellationToken cancellationToken = default)
        => await _mediator.Send(new GetMyAttendanceQuery(startDate, endDate), cancellationToken);

    /// <summary>
    /// Gets the caller's own month summary.
    /// </summary>
    /// <param name="year">The year.</param>
    /// <param name="month">The month (1-12).</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>Counts of present, late, absent and other days.</returns>
    [HttpGet("me/summary")]
    [Authorize(Policy = PolicyNames.Attendance.Self)]
    public async Task<ApiResponse<AttendanceSummaryDto>> GetMyAttendanceSummary([FromQuery] int year, [FromQuery] int month, CancellationToken cancellationToken = default)
        => await _mediator.Send(new GetMyAttendanceSummaryQuery(year, month), cancellationToken);

    /// <summary>
    /// Gets the caller's own correction requests.
    /// </summary>
    /// <param name="query">Paging and status filter.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>A paginated list of the caller's correction requests.</returns>
    [HttpGet("corrections/mine")]
    [Authorize(Policy = PolicyNames.Attendance.Self)]
    public async Task<ApiResponse<PagedResponse<AttendanceCorrectionDto>>> GetMyCorrections([FromQuery] GetMyCorrectionsQuery query, CancellationToken cancellationToken = default)
        => await _mediator.Send(query, cancellationToken);

    /// <summary>
    /// Gets the daily register: every employee of the company on a date with their attendance that day.
    /// </summary>
    /// <param name="query">Date, search, department and paging.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>A paginated register.</returns>
    [HttpGet("daily")]
    [Authorize(Policy = PolicyNames.Attendance.View)]
    public async Task<ApiResponse<PagedResponse<DailyAttendanceRowDto>>> GetDaily([FromQuery] GetDailyAttendanceQuery query, CancellationToken cancellationToken = default)
        => await _mediator.Send(query, cancellationToken);

    /// <summary>
    /// Sets an employee's attendance for one day (creates or overwrites the record).
    /// </summary>
    /// <param name="command">Employee, day, status and times.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The saved record.</returns>
    [HttpPost("manual")]
    [Authorize(Policy = PolicyNames.Attendance.Manage)]
    public async Task<ApiResponse<AttendanceRecordDto>> Mark([FromBody] MarkAttendanceCommand command, CancellationToken cancellationToken = default)
        => await _mediator.Send(command, cancellationToken);

    /// <summary>
    /// Gets the attendance history for a specific employee across a date range.
    /// </summary>
    /// <param name="employeeId">The employee ID.</param>
    /// <param name="startDate">First day of the range.</param>
    /// <param name="endDate">Last day of the range.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>A list of attendance records.</returns>
    [HttpGet("{employeeId:int}")]
    [Authorize(Policy = PolicyNames.Attendance.View)]
    public async Task<ApiResponse<IReadOnlyList<AttendanceRecordDto>>> GetAttendanceHistory(int employeeId, [FromQuery] DateOnly startDate, [FromQuery] DateOnly endDate, CancellationToken cancellationToken = default)
        => await _mediator.Send(new GetAttendanceHistoryQuery(employeeId, startDate, endDate), cancellationToken);

    /// <summary>
    /// Gets a monthly attendance aggregation summary for an employee.
    /// </summary>
    /// <param name="employeeId">The employee ID.</param>
    /// <param name="month">The month (1-12).</param>
    /// <param name="year">The year.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>Monthly summary stats.</returns>
    [HttpGet("summary")]
    [Authorize(Policy = PolicyNames.Attendance.View)]
    public async Task<ApiResponse<AttendanceSummaryDto>> GetSummary([FromQuery] int employeeId, [FromQuery] int month, [FromQuery] int year, CancellationToken cancellationToken = default)
        => await _mediator.Send(new GetAttendanceSummaryQuery(employeeId, month, year), cancellationToken);

    /// <summary>
    /// Submits a correction request for a specific attendance record.
    /// </summary>
    /// <param name="id">The attendance record ID.</param>
    /// <param name="command">The correction command payload.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>A confirmation response.</returns>
    [HttpPost("{id:int}/correction")]
    [Authorize(Policy = PolicyNames.Attendance.Self)]
    public async Task<ApiResponse<bool>> RequestCorrection(int id, [FromBody] RequestAttendanceCorrectionCommand command, CancellationToken cancellationToken = default)
        => await _mediator.Send(command with { AttendanceRecordId = id }, cancellationToken);

    /// <summary>
    /// Gets a paginated list of attendance correction requests for review.
    /// <c>awaitingMe=true</c> lists only the requests the caller can decide now.
    /// </summary>
    /// <param name="query">Pagination, status filter and the waiting-for-me switch.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>A paginated list of correction requests.</returns>
    [HttpGet("corrections")]
    [Authorize(Policy = PolicyNames.Attendance.View)]
    public async Task<ApiResponse<PagedResponse<AttendanceCorrectionDto>>> GetCorrections([FromQuery] GetAttendanceCorrectionsListQuery query, CancellationToken cancellationToken = default)
        => await _mediator.Send(query, cancellationToken);

    /// <summary>
    /// Approves an attendance correction request: the employee's manager approves a pending one (it goes to HR when the company
    /// has HR confirm corrections), HR approves any open one and the attendance is corrected.
    /// </summary>
    /// <param name="id">The correction ID.</param>
    /// <param name="command">Optional approval command.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>A confirmation response.</returns>
    [HttpPatch("corrections/{id:int}/approve")]
    [Authorize(Policy = PolicyNames.Attendance.Approve)]
    public async Task<ApiResponse<bool>> ApproveCorrection(int id, [FromBody] ApproveAttendanceCorrectionCommand? command, CancellationToken cancellationToken = default)
        => await _mediator.Send((command ?? new ApproveAttendanceCorrectionCommand(id, null)) with { Id = id }, cancellationToken);

    /// <summary>
    /// Rejects an attendance correction request: the employee's manager a pending one, HR any open one.
    /// </summary>
    /// <param name="id">The correction ID.</param>
    /// <param name="command">Optional rejection command.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>A confirmation response.</returns>
    [HttpPatch("corrections/{id:int}/reject")]
    [Authorize(Policy = PolicyNames.Attendance.Approve)]
    public async Task<ApiResponse<bool>> RejectCorrection(int id, [FromBody] RejectAttendanceCorrectionCommand? command, CancellationToken cancellationToken = default)
        => await _mediator.Send((command ?? new RejectAttendanceCorrectionCommand(id, null)) with { Id = id }, cancellationToken);

    /// <summary>
    /// Bulk imports attendance records from biometric devices or external systems.
    /// </summary>
    /// <param name="command">The batch import command.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The total number of records processed.</returns>
    [HttpPost("bulk-import")]
    [Authorize(Policy = PolicyNames.Attendance.Manage)]
    public async Task<ApiResponse<int>> BulkImport([FromBody] BulkImportAttendanceCommand command, CancellationToken cancellationToken = default)
        => await _mediator.Send(command, cancellationToken);

    /// <summary>
    /// Retrieves real-time presence dashboard for active company employees.
    /// </summary>
    /// <param name="companyId">The company ID.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>Real-time attendance metrics.</returns>
    [HttpGet("live-status")]
    [Authorize(Policy = PolicyNames.Attendance.View)]
    public async Task<ApiResponse<LiveAttendanceStatusDto>> GetLiveStatus([FromQuery] int? companyId = null, CancellationToken cancellationToken = default)
        => await _mediator.Send(new GetLiveAttendanceStatusQuery(companyId), cancellationToken);

    /// <summary>
    /// Pushes biometric device punch logs into the system.
    /// </summary>
    /// <param name="command">The biometric punches payload.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>Number of punches processed.</returns>
    [HttpPost("device-punches")]
    [Authorize(Policy = PolicyNames.Attendance.Manage)]
    public async Task<ApiResponse<int>> PushDevicePunches([FromBody] PushBiometricDevicePunchesCommand command, CancellationToken cancellationToken = default)
        => await _mediator.Send(command, cancellationToken);

    #endregion
}
