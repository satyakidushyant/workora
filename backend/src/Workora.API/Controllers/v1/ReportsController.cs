using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MediatR;
using Workora.API.Extensions;
using Workora.API.Filters;
using Workora.Application.Features.Reports.DTOs;
using Workora.Application.Features.Reports.Queries;
using Workora.Domain.Enums;
using Workora.Shared.Constants.Authorization;
using Workora.Shared.Responses;

namespace Workora.API.Controllers.v1;

/// <summary>
/// Controller for the standard reports (headcount, attrition, leave, attendance, payroll cost) and their Excel files.
/// HR and payroll see the whole company, or every company they have; a manager sees their direct reports.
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
    /// Gets what the caller may see in Reports.
    /// </summary>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>Whether the reports cover only the caller's team, show payroll, can be exported and combine companies.</returns>
    [HttpGet("options")]
    [Authorize(Policy = PolicyNames.Reports.View)]
    public async Task<ApiResponse<ReportOptionsDto>> GetOptions(CancellationToken cancellationToken = default)
        => await _mediator.Send(new GetReportOptionsQuery(), cancellationToken);

    /// <summary>
    /// Gets the people in place today, by group, and the last 12 months.
    /// </summary>
    /// <param name="allCompanies">Combine every company of the caller.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The headcount report.</returns>
    [HttpGet("headcount")]
    [Authorize(Policy = PolicyNames.Reports.View)]
    public async Task<ApiResponse<HeadcountReportDto>> GetHeadcount([FromQuery] bool allCompanies = false, CancellationToken cancellationToken = default)
        => await _mediator.Send(new GetHeadcountReportQuery(allCompanies), cancellationToken);

    /// <summary>
    /// Gets the leavers of a year against its average headcount.
    /// </summary>
    /// <param name="year">The year (this year when empty).</param>
    /// <param name="allCompanies">Combine every company of the caller.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The attrition report.</returns>
    [HttpGet("attrition")]
    [Authorize(Policy = PolicyNames.Reports.View)]
    public async Task<ApiResponse<AttritionReportDto>> GetAttrition([FromQuery] int? year = null, [FromQuery] bool allCompanies = false,
        CancellationToken cancellationToken = default)
        => await _mediator.Send(new GetAttritionReportQuery(year, allCompanies), cancellationToken);

    /// <summary>
    /// Gets leave taken against leave allocated in a year.
    /// </summary>
    /// <param name="year">The year (this year when empty).</param>
    /// <param name="allCompanies">Combine every company of the caller.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The leave report.</returns>
    [HttpGet("leave")]
    [Authorize(Policy = PolicyNames.Reports.View)]
    public async Task<ApiResponse<LeaveReportDto>> GetLeave([FromQuery] int? year = null, [FromQuery] bool allCompanies = false,
        CancellationToken cancellationToken = default)
        => await _mediator.Send(new GetLeaveReportQuery(year, allCompanies), cancellationToken);

    /// <summary>
    /// Gets the attendance of a month.
    /// </summary>
    /// <param name="year">The year (this year when empty).</param>
    /// <param name="month">The month, 1 to 12 (this month when empty).</param>
    /// <param name="allCompanies">Combine every company of the caller.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The attendance report.</returns>
    [HttpGet("attendance")]
    [Authorize(Policy = PolicyNames.Reports.View)]
    public async Task<ApiResponse<AttendanceReportDto>> GetAttendance([FromQuery] int? year = null, [FromQuery] int? month = null,
        [FromQuery] bool allCompanies = false, CancellationToken cancellationToken = default)
        => await _mediator.Send(new GetAttendanceReportQuery(year, month, allCompanies), cancellationToken);

    /// <summary>
    /// Gets the payroll cost of recent months (needs payroll access as well).
    /// </summary>
    /// <param name="months">How many months, 1 to 24 (12 when empty).</param>
    /// <param name="allCompanies">Combine every company of the caller.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The payroll cost report.</returns>
    [HttpGet("payroll")]
    [Authorize(Policy = PolicyNames.Reports.View)]
    public async Task<ApiResponse<PayrollReportDto>> GetPayroll([FromQuery] int? months = null, [FromQuery] bool allCompanies = false,
        CancellationToken cancellationToken = default)
        => await _mediator.Send(new GetPayrollReportQuery(months, allCompanies), cancellationToken);

    /// <summary>
    /// Downloads a report as an Excel file.
    /// </summary>
    /// <param name="kind">The report: headcount, attrition, leave, attendance or payroll.</param>
    /// <param name="year">The year, for attrition, leave and attendance.</param>
    /// <param name="month">The month, for attendance.</param>
    /// <param name="months">How many months, for payroll.</param>
    /// <param name="allCompanies">Combine every company of the caller.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The .xlsx file.</returns>
    [HttpGet("{kind}/export")]
    [Authorize(Policy = PolicyNames.Reports.Export)]
    public async Task<IActionResult> Export(ReportKind kind, [FromQuery] int? year = null, [FromQuery] int? month = null, [FromQuery] int? months = null,
        [FromQuery] bool allCompanies = false, CancellationToken cancellationToken = default)
        => this.ToFileResult(await _mediator.Send(new ExportReportQuery(kind, year, month, months, allCompanies), cancellationToken));

    #endregion

    #region Report builder
    /// <summary>
    /// What the report builder offers the caller: data sets with their columns, saved reports and limits.
    /// </summary>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The options.</returns>
    [HttpGet("builder/options")]
    [Authorize(Policy = PolicyNames.Reports.View)]
    public async Task<ApiResponse<ReportBuilderOptionsDto>> GetBuilderOptions(CancellationToken cancellationToken = default)
        => await _mediator.Send(new GetReportBuilderOptionsQuery(), cancellationToken);

    /// <summary>
    /// Runs a builder report and returns its first rows.
    /// </summary>
    /// <param name="query">The definition and whether to combine every company.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The columns, the first rows and the row count.</returns>
    [HttpPost("builder/run")]
    [Authorize(Policy = PolicyNames.Reports.View)]
    public async Task<ApiResponse<ReportBuilderResultDto>> RunBuilderReport([FromBody] RunReportQuery query, CancellationToken cancellationToken = default)
        => await _mediator.Send(query, cancellationToken);

    /// <summary>
    /// Downloads a builder report with every row as an Excel file.
    /// </summary>
    /// <param name="query">The definition, whether to combine every company and the file's name.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The .xlsx file.</returns>
    [HttpPost("builder/export")]
    [Authorize(Policy = PolicyNames.Reports.Export)]
    public async Task<IActionResult> ExportBuilderReport([FromBody] ExportBuiltReportQuery query, CancellationToken cancellationToken = default)
        => this.ToFileResult(await _mediator.Send(query, cancellationToken));

    /// <summary>
    /// Saves a builder report under a name.
    /// </summary>
    /// <param name="command">The name, sharing and definition.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The saved report.</returns>
    [HttpPost("builder/saved")]
    [Authorize(Policy = PolicyNames.Reports.View)]
    public async Task<ApiResponse<SavedReportDto>> SaveBuilderReport([FromBody] SaveReportCommand command, CancellationToken cancellationToken = default)
        => await _mediator.Send(command with { Id = null }, cancellationToken);

    /// <summary>
    /// Changes one of the caller's saved reports.
    /// </summary>
    /// <param name="id">The saved report.</param>
    /// <param name="command">The name, sharing and definition.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The saved report.</returns>
    [HttpPut("builder/saved/{id:guid}")]
    [Authorize(Policy = PolicyNames.Reports.View)]
    public async Task<ApiResponse<SavedReportDto>> UpdateBuilderReport(Guid id, [FromBody] SaveReportCommand command, CancellationToken cancellationToken = default)
        => await _mediator.Send(command with { Id = id }, cancellationToken);

    /// <summary>
    /// Deletes one of the caller's saved reports.
    /// </summary>
    /// <param name="id">The saved report.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>True when deleted.</returns>
    [HttpDelete("builder/saved/{id:guid}")]
    [Authorize(Policy = PolicyNames.Reports.View)]
    public async Task<ApiResponse<bool>> DeleteBuilderReport(Guid id, CancellationToken cancellationToken = default)
        => await _mediator.Send(new DeleteSavedReportCommand(id), cancellationToken);

    #endregion
}
