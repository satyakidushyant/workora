using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MediatR;
using Workora.API.Filters;
using Workora.Application.Features.Reports.Commands;
using Workora.Application.Features.Reports.DTOs;
using Workora.Application.Features.Reports.Queries;
using Workora.Shared.Constants.Authorization;
using Workora.Shared.Responses;

namespace Workora.API.Controllers.v1;

/// <summary>
/// Controller for corporate reporting, headcount trends, leave utilization, and payroll expense analytics.
/// </summary>
[ApiController]
[Route("api/v1/reports")]
[RequiresModule(ModuleCodes.Reports)]
public class ReportsController : ControllerBase
{
    private readonly IMediator _mediator;

    /// <summary>
    /// Initializes a new instance of the <see cref="ReportsController"/> class.
    /// </summary>
    /// <param name="mediator">The mediator instance.</param>
    public ReportsController(IMediator mediator)
    {
        _mediator = mediator;
    }

    #region Reports
    /// <summary>
    /// Generates headcount growth, retention, and turnover metrics.
    /// </summary>
    /// <param name="companyId">The optional company ID.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>Headcount analytics.</returns>
    [HttpGet("headcount")]
    [Authorize(Policy = PolicyNames.Reports.View)]
    public async Task<ApiResponse<HeadcountReportDto>> GetHeadcountReport([FromQuery] int? companyId = null, CancellationToken cancellationToken = default)
        => await _mediator.Send(new GetHeadcountReportQuery(companyId), cancellationToken);

    /// <summary>
    /// Generates attendance and punctuality analytics.
    /// </summary>
    /// <param name="companyId">The optional company ID.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>Attendance analytics.</returns>
    [HttpGet("attendance")]
    [Authorize(Policy = PolicyNames.Reports.View)]
    public async Task<ApiResponse<AttendanceReportDto>> GetAttendanceReport([FromQuery] int? companyId = null, CancellationToken cancellationToken = default)
        => await _mediator.Send(new GetAttendanceReportQuery(companyId), cancellationToken);

    /// <summary>
    /// Generates leave type utilization breakdown analytics.
    /// </summary>
    /// <param name="companyId">Company (defaults to the active one).</param>
    /// <param name="year">The year (defaults to the current one).</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>Leave utilization statistics.</returns>
    [HttpGet("leave")]
    [Authorize(Policy = PolicyNames.Reports.View)]
    public async Task<ApiResponse<LeaveReportDto>> GetLeaveReport([FromQuery] int? companyId = null, [FromQuery] int? year = null, CancellationToken cancellationToken = default)
        => await _mediator.Send(new GetLeaveReportQuery(companyId, year), cancellationToken);

    /// <summary>
    /// Generates payroll expenditure history trends.
    /// </summary>
    /// <param name="companyId">The optional company ID.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>Payroll analytics.</returns>
    [HttpGet("payroll")]
    [Authorize(Policy = PolicyNames.Reports.View)]
    public async Task<ApiResponse<PayrollReportDto>> GetPayrollReport([FromQuery] int? companyId = null, CancellationToken cancellationToken = default)
        => await _mediator.Send(new GetPayrollReportQuery(companyId), cancellationToken);

    /// <summary>
    /// Generates attrition and turnover rate metrics.
    /// </summary>
    /// <param name="companyId">Optional company ID.</param>
    /// <param name="year">Calendar year filter (defaults to current year).</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>Attrition report metrics.</returns>
    [HttpGet("attrition")]
    [Authorize(Policy = PolicyNames.Reports.View)]
    public async Task<ApiResponse<AttritionReportDto>> GetAttritionReport([FromQuery] int? companyId = null, [FromQuery] int year = 0, CancellationToken cancellationToken = default)
        => await _mediator.Send(new GetAttritionReportQuery(companyId, year == 0 ? DateTime.UtcNow.Year : year), cancellationToken);

    /// <summary>
    /// Generates a custom dynamic Excel report export.
    /// </summary>
    /// <param name="command">Custom export request payload.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>Export file metadata.</returns>
    [HttpPost("custom/export")]
    [Authorize(Policy = PolicyNames.Reports.Export)]
    public async Task<ApiResponse<CustomReportExportDto>> ExportCustomReport([FromBody] ExportCustomReportCommand command, CancellationToken cancellationToken = default)
        => await _mediator.Send(command, cancellationToken);

    #endregion
}
