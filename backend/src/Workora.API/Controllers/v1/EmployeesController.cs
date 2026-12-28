using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MediatR;
using Workora.API.Extensions;
using Workora.API.Filters;
using Workora.API.Models;
using Workora.Application.Features.Employees.Commands;
using Workora.Application.Features.Employees.DTOs;
using Workora.Application.Features.Employees.Queries;
using Workora.Shared.Constants.Authorization;
using Workora.Shared.Responses;

namespace Workora.API.Controllers.v1;

/// <summary>
/// Controller for managing the core employee directory, profiles, lifecycle, and org chart.
/// </summary>
[ApiController]
[Route("api/v1/employees")]
[RequiresModule(ModuleCodes.Employee)]
public class EmployeesController : ControllerBase
{
    /// <summary>An import file (2 MB) plus multipart overhead.</summary>
    private const long MaxImportRequestBytes = (2 * 1024 * 1024) + (256 * 1024);

    private readonly IMediator _mediator;

    /// <summary>
    /// Initializes a new instance of the <see cref="EmployeesController"/> class.
    /// </summary>
    /// <param name="mediator">The mediator instance.</param>
    public EmployeesController(IMediator mediator)
    {
        _mediator = mediator;
    }

    #region Employees
    /// <summary>
    /// Gets a paginated list of employees with optional filtering.
    /// </summary>
    /// <param name="query">The search, department, branch, and status filters.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>A paginated list of employee summaries.</returns>
    [HttpGet]
    [Authorize(Policy = PolicyNames.Employees.View)]
    public async Task<ApiResponse<PagedResponse<EmployeeDto>>> GetEmployees([FromQuery] GetEmployeesListQuery query, CancellationToken cancellationToken = default)
        => await _mediator.Send(query, cancellationToken);

    /// <summary>
    /// Gets the authenticated employee's own profile.
    /// </summary>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The employee details.</returns>
    [HttpGet("me")]
    [Authorize]
    public async Task<ApiResponse<EmployeeDetailDto>> GetMyProfile(CancellationToken cancellationToken = default)
        => await _mediator.Send(new GetMyEmployeeProfileQuery(), cancellationToken);

    /// <summary>
    /// Allows the authenticated employee to update their own contact information.
    /// </summary>
    /// <param name="command">The self-service update command payload.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The updated employee profile.</returns>
    [HttpPut("me")]
    [Authorize]
    public async Task<ApiResponse<EmployeeDetailDto>> UpdateMyProfile([FromBody] UpdateMyEmployeeProfileCommand command, CancellationToken cancellationToken = default)
        => await _mediator.Send(command, cancellationToken);

    /// <summary>
    /// Exports the employee list based on criteria (CSV/Excel data payload).
    /// </summary>
    /// <param name="query">The filter query.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The list of employees.</returns>
    [HttpGet("export")]
    [Authorize(Policy = PolicyNames.Employees.View)]
    public async Task<ApiResponse<IReadOnlyList<EmployeeDto>>> ExportEmployees([FromQuery] ExportEmployeesQuery query, CancellationToken cancellationToken = default)
        => await _mediator.Send(query, cancellationToken);

    /// <summary>
    /// Gets full details for a specific employee by ID.
    /// </summary>
    /// <param name="id">The employee ID.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The employee detail DTO.</returns>
    [HttpGet("{id:guid}")]
    [Authorize(Policy = PolicyNames.Employees.View)]
    public async Task<ApiResponse<EmployeeDetailDto>> GetEmployeeById(Guid id, CancellationToken cancellationToken = default)
        => await _mediator.Send(new GetEmployeeByIdQuery(id), cancellationToken);

    /// <summary>
    /// Onboards a new employee into the system.
    /// </summary>
    /// <param name="command">The create employee command payload.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The newly created employee.</returns>
    [HttpPost]
    [Authorize(Policy = PolicyNames.Employees.Create)]
    public async Task<ApiResponse<EmployeeDto>> CreateEmployee([FromBody] CreateEmployeeCommand command, CancellationToken cancellationToken = default)
        => await _mediator.Send(command, cancellationToken);

    /// <summary>
    /// Updates an existing employee profile.
    /// </summary>
    /// <param name="id">The employee ID.</param>
    /// <param name="command">The update command payload.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The updated employee summary.</returns>
    [HttpPut("{id:guid}")]
    [Authorize(Policy = PolicyNames.Employees.Update)]
    public async Task<ApiResponse<EmployeeDto>> UpdateEmployee(Guid id, [FromBody] UpdateEmployeeCommand command, CancellationToken cancellationToken = default)
        => await _mediator.Send(command with { Id = id }, cancellationToken);

    /// <summary>
    /// Transfers an employee to a different department, designation, or branch.
    /// </summary>
    /// <param name="id">The employee ID.</param>
    /// <param name="command">The transfer command payload.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The updated employee.</returns>
    [HttpPatch("{id:guid}/transfer")]
    [Authorize(Policy = PolicyNames.Employees.Transfer)]
    public async Task<ApiResponse<EmployeeDto>> TransferEmployee(Guid id, [FromBody] TransferEmployeeCommand command, CancellationToken cancellationToken = default)
        => await _mediator.Send(command with { Id = id }, cancellationToken);

    /// <summary>
    /// Terminates an employee's employment.
    /// </summary>
    /// <param name="id">The employee ID.</param>
    /// <param name="command">The termination command payload.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>A confirmation response.</returns>
    [HttpPatch("{id:guid}/terminate")]
    [Authorize(Policy = PolicyNames.Employees.Terminate)]
    public async Task<ApiResponse<bool>> TerminateEmployee(Guid id, [FromBody] TerminateEmployeeCommand command, CancellationToken cancellationToken = default)
        => await _mediator.Send(command with { Id = id }, cancellationToken);

    /// <summary>
    /// Reactivates a previously terminated employee.
    /// </summary>
    /// <param name="id">The employee ID.</param>
    /// <param name="command">The rehire command payload.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The reactivated employee.</returns>
    [HttpPatch("{id:guid}/reactivate")]
    [Authorize(Policy = PolicyNames.Employees.Update)]
    public async Task<ApiResponse<EmployeeDto>> ReactivateEmployee(Guid id, [FromBody] ReactivateEmployeeCommand command, CancellationToken cancellationToken = default)
        => await _mediator.Send(command with { Id = id }, cancellationToken);

    /// <summary>
    /// Gets the organizational hierarchy reporting chain for an employee.
    /// </summary>
    /// <param name="id">The employee ID.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The org chart node tree.</returns>
    [HttpGet("{id:guid}/org-chart")]
    [Authorize(Policy = PolicyNames.Employees.View)]
    public async Task<ApiResponse<OrgChartNodeDto>> GetEmployeeOrgChart(Guid id, CancellationToken cancellationToken = default)
        => await _mediator.Send(new GetEmployeeOrgChartQuery(id), cancellationToken);

    /// <summary>
    /// Gets the career employment history for an employee.
    /// </summary>
    /// <param name="id">The employee ID.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>A list of career transition events.</returns>
    [HttpGet("{id:guid}/employment-history")]
    [Authorize(Policy = PolicyNames.Employees.View)]
    public async Task<ApiResponse<IReadOnlyList<EmploymentHistoryDto>>> GetEmploymentHistory(Guid id, CancellationToken cancellationToken = default)
        => await _mediator.Send(new GetEmployeeEmploymentHistoryQuery(id), cancellationToken);

    /// <summary>
    /// Lists all direct subordinate reports for an employee.
    /// </summary>
    /// <param name="id">The manager's employee ID.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>A list of reporting employees.</returns>
    [HttpGet("{id:guid}/direct-reports")]
    [Authorize(Policy = PolicyNames.Employees.View)]
    public async Task<ApiResponse<IReadOnlyList<EmployeeDto>>> GetDirectReports(Guid id, CancellationToken cancellationToken = default)
        => await _mediator.Send(new GetEmployeeDirectReportsQuery(id), cancellationToken);

    /// <summary>
    /// Adds or updates an emergency contact for an employee.
    /// </summary>
    /// <param name="id">The employee ID.</param>
    /// <param name="command">The contact command payload.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>A confirmation response.</returns>
    [HttpPost("{id:guid}/emergency-contacts")]
    [Authorize(Policy = PolicyNames.Employees.Update)]
    public async Task<ApiResponse<bool>> UpsertEmergencyContact(Guid id, [FromBody] UpsertEmergencyContactCommand command, CancellationToken cancellationToken = default)
        => await _mediator.Send(command with { EmployeeId = id }, cancellationToken);

    /// <summary>
    /// Creates or updates bank disbursement details for an employee.
    /// </summary>
    /// <param name="id">The employee ID.</param>
    /// <param name="command">The bank details command payload.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>A confirmation response.</returns>
    [HttpPut("{id:guid}/bank-details")]
    [Authorize(Policy = PolicyNames.Employees.Update)]
    public async Task<ApiResponse<bool>> UpsertBankDetails(Guid id, [FromBody] UpsertBankDetailsCommand command, CancellationToken cancellationToken = default)
        => await _mediator.Send(command with { EmployeeId = id }, cancellationToken);

    /// <summary>
    /// Sets an employee's PAN, UAN and ESIC number.
    /// </summary>
    /// <param name="id">The employee ID.</param>
    /// <param name="command">The statutory numbers.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>A confirmation response.</returns>
    [HttpPut("{id:guid}/statutory-ids")]
    [Authorize(Policy = PolicyNames.Employees.Update)]
    public async Task<ApiResponse<bool>> SetStatutoryIds(Guid id, [FromBody] SetStatutoryIdsCommand command, CancellationToken cancellationToken = default)
        => await _mediator.Send(command with { EmployeeId = id }, cancellationToken);

    /// <summary>
    /// Bulk uploads new employee records into the system.
    /// </summary>
    /// <param name="command">The bulk employee payload.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>Number of created employee records.</returns>
    [HttpPost("bulk-import")]
    [Authorize(Policy = PolicyNames.Employees.Create)]
    [Deprecated("2026-12-11", "2027-06-30", "/api/v1/employees/import")]
    public async Task<ApiResponse<int>> BulkImport([FromBody] BulkImportEmployeesCommand command, CancellationToken cancellationToken = default)
        => await _mediator.Send(command, cancellationToken);

    /// <summary>
    /// Downloads the employee import template (FR-13.5) with the active company's branches, departments and designations.
    /// </summary>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>An .xlsx workbook.</returns>
    [HttpGet("import/template")]
    [Authorize(Policy = PolicyNames.Employees.Create)]
    public async Task<IActionResult> ImportTemplate(CancellationToken cancellationToken = default)
        => this.ToFileResult(await _mediator.Send(new GetEmployeeImportTemplateQuery(), cancellationToken));

    /// <summary>
    /// Checks an .xlsx or .csv file of new employees and lists each row's problems, without saving anything (FR-13.5).
    /// </summary>
    /// <param name="form">The uploaded file.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>What importing the file would do.</returns>
    [HttpPost("import/preview")]
    [Authorize(Policy = PolicyNames.Employees.Create)]
    [Consumes("multipart/form-data")]
    [RequestSizeLimit(MaxImportRequestBytes)]
    [RequestFormLimits(MultipartBodyLengthLimit = MaxImportRequestBytes)]
    public async Task<ApiResponse<EmployeeImportPreviewDto>> PreviewImport([FromForm] EmployeeImportForm form, CancellationToken cancellationToken = default)
        => await _mediator.Send(new PreviewEmployeeImportCommand(form.File.ToUploadedFile()), cancellationToken);

    /// <summary>
    /// Adds every employee in the file to the active company, or none if any row has a problem; seats are checked for the whole file (FR-13.5, FR-02.6).
    /// </summary>
    /// <param name="form">The uploaded file.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>How many employees were added.</returns>
    [HttpPost("import")]
    [Authorize(Policy = PolicyNames.Employees.Create)]
    [Consumes("multipart/form-data")]
    [RequestSizeLimit(MaxImportRequestBytes)]
    [RequestFormLimits(MultipartBodyLengthLimit = MaxImportRequestBytes)]
    public async Task<ApiResponse<EmployeeImportResultDto>> Import([FromForm] EmployeeImportForm form, CancellationToken cancellationToken = default)
        => await _mediator.Send(new ImportEmployeesCommand(form.File.ToUploadedFile()), cancellationToken);

    /// <summary>
    /// Promotes an employee to a new designation.
    /// </summary>
    /// <param name="id">The employee ID.</param>
    /// <param name="command">The promotion command payload.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The updated employee.</returns>
    [HttpPatch("{id:guid}/promote")]
    [Authorize(Policy = PolicyNames.Employees.Update)]
    public async Task<ApiResponse<EmployeeDto>> PromoteEmployee(Guid id, [FromBody] PromoteEmployeeCommand command, CancellationToken cancellationToken = default)
        => await _mediator.Send(command with { Id = id }, cancellationToken);

    #endregion
}
