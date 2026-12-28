using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MediatR;
using Workora.API.Extensions;
using Workora.API.Filters;
using Workora.Application.Features.Payroll.Commands;
using Workora.Application.Features.Payroll.DTOs;
using Workora.Application.Features.Payroll.Queries;
using Workora.Shared.Constants.Authorization;
using Workora.Shared.Responses;

namespace Workora.API.Controllers.v1;

/// <summary>
/// Controller for salary compensation templates, employee assignments, monthly payroll cycles, and payslips.
/// </summary>
[ApiController]
[Route("api/v1/payroll")]
[RequiresModule(ModuleCodes.Payroll)]
public class PayrollController : ControllerBase
{
    private readonly IMediator _mediator;

    /// <summary>
    /// Initializes a new instance of the <see cref="PayrollController"/> class.
    /// </summary>
    /// <param name="mediator">The mediator instance.</param>
    public PayrollController(IMediator mediator)
    {
        _mediator = mediator;
    }

    #region Payroll
    /// <summary>
    /// Lists all salary structures for a company.
    /// </summary>
    /// <param name="companyId">The company ID.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>A list of salary structures.</returns>
    [HttpGet("structures")]
    [Authorize(Policy = PolicyNames.Payroll.Manage)]
    public async Task<ApiResponse<IReadOnlyList<SalaryStructureDto>>> GetStructures([FromQuery] Guid? companyId = null, CancellationToken cancellationToken = default)
        => await _mediator.Send(new GetSalaryStructuresListQuery(companyId), cancellationToken);

    /// <summary>
    /// Gets a specific salary structure by ID.
    /// </summary>
    /// <param name="id">The salary structure ID.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The salary structure details.</returns>
    [HttpGet("structures/{id:guid}")]
    [Authorize(Policy = PolicyNames.Payroll.Manage)]
    public async Task<ApiResponse<SalaryStructureDto>> GetStructureById(Guid id, CancellationToken cancellationToken = default)
        => await _mediator.Send(new GetSalaryStructureByIdQuery(id), cancellationToken);

    /// <summary>
    /// Creates a new salary structure template with component breakdowns.
    /// </summary>
    /// <param name="command">The creation command payload.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The created salary structure.</returns>
    [HttpPost("structures")]
    [Authorize(Policy = PolicyNames.Payroll.Manage)]
    public async Task<ApiResponse<SalaryStructureDto>> CreateStructure([FromBody] CreateSalaryStructureCommand command, CancellationToken cancellationToken = default)
        => await _mediator.Send(command, cancellationToken);

    /// <summary>
    /// Works out a full month's pay for a monthly basic under structure lines that are not saved yet, checking their formulas.
    /// </summary>
    /// <param name="query">The monthly basic and the lines.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The payslip lines with gross, deductions and net.</returns>
    [HttpPost("structures/preview")]
    [Authorize(Policy = PolicyNames.Payroll.Manage)]
    public async Task<ApiResponse<SalaryPreviewDto>> PreviewStructure([FromBody] PreviewSalaryStructureQuery query, CancellationToken cancellationToken = default)
        => await _mediator.Send(query, cancellationToken);

    /// <summary>
    /// Updates an existing salary structure template.
    /// </summary>
    /// <param name="id">The salary structure ID.</param>
    /// <param name="command">The update command payload.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The updated salary structure.</returns>
    [HttpPut("structures/{id:guid}")]
    [Authorize(Policy = PolicyNames.Payroll.Manage)]
    public async Task<ApiResponse<SalaryStructureDto>> UpdateStructure(Guid id, [FromBody] UpdateSalaryStructureCommand command, CancellationToken cancellationToken = default)
        => await _mediator.Send(command with { Id = id }, cancellationToken);

    /// <summary>
    /// Assigns a salary structure and base rate to an employee.
    /// </summary>
    /// <param name="command">The assignment command payload.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>A confirmation response.</returns>
    [HttpPost("assign-structure")]
    [Authorize(Policy = PolicyNames.Payroll.Manage)]
    public async Task<ApiResponse<bool>> AssignStructure([FromBody] AssignSalaryStructureCommand command, CancellationToken cancellationToken = default)
        => await _mediator.Send(command, cancellationToken);

    /// <summary>
    /// Gets the current active salary compensation structure for an employee.
    /// </summary>
    /// <param name="employeeId">The employee ID.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The active salary assignment.</returns>
    [HttpGet("employee-structure/{employeeId:guid}")]
    [Authorize(Policy = PolicyNames.Payroll.View)]
    public async Task<ApiResponse<EmployeeSalaryAssignmentDto>> GetEmployeeStructure(Guid employeeId, CancellationToken cancellationToken = default)
        => await _mediator.Send(new GetEmployeeSalaryStructureQuery(employeeId), cancellationToken);

    /// <summary>
    /// Gets a paginated list of payroll run cycles.
    /// </summary>
    /// <param name="query">Pagination and status filter.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>A paginated list of payroll runs.</returns>
    [HttpGet("runs")]
    [Authorize(Policy = PolicyNames.Payroll.View)]
    public async Task<ApiResponse<PagedResponse<PayrollRunDto>>> GetRuns([FromQuery] GetPayrollRunsListQuery query, CancellationToken cancellationToken = default)
        => await _mediator.Send(query, cancellationToken);

    /// <summary>
    /// Gets how a month of the active company is covered by regular payroll runs (FR-28.1): not yet, by one company-wide run,
    /// or branch by branch, with each active branch, how many of its people the month pays and its run.
    /// </summary>
    /// <param name="year">The year.</param>
    /// <param name="month">The month (1-12).</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>An API response with the month's coverage.</returns>
    [HttpGet("runs/coverage")]
    [Authorize(Policy = PolicyNames.Payroll.View)]
    public async Task<ApiResponse<PayrollCoverageDto>> GetRunCoverage([FromQuery] int year, [FromQuery] int month, CancellationToken cancellationToken = default)
        => await _mediator.Send(new GetPayrollCoverageQuery(year, month), cancellationToken);

    /// <summary>
    /// Gets detailed information for a specific payroll run with all payslips.
    /// </summary>
    /// <param name="id">The payroll run ID.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The payroll run details.</returns>
    [HttpGet("runs/{id:guid}")]
    [Authorize(Policy = PolicyNames.Payroll.View)]
    public async Task<ApiResponse<PayrollRunDetailDto>> GetRunById(Guid id, CancellationToken cancellationToken = default)
        => await _mediator.Send(new GetPayrollRunByIdQuery(id), cancellationToken);

    /// <summary>
    /// Calculates and initiates a monthly payroll computation cycle for the whole company, or for one branch when
    /// <c>branchId</c> is given (FR-28.1). A month is run for the whole company or branch by branch, never both.
    /// </summary>
    /// <param name="command">The payroll run command payload (company, month, year and optional branch).</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The calculated payroll run.</returns>
    [HttpPost("runs")]
    [Authorize(Policy = PolicyNames.Payroll.Manage)]
    public async Task<ApiResponse<PayrollRunDetailDto>> CreateRun([FromBody] CreatePayrollRunCommand command, CancellationToken cancellationToken = default)
        => await _mediator.Send(command, cancellationToken);

    /// <summary>
    /// Adds an off-cycle adjustment run correcting a locked month of the active company.
    /// </summary>
    /// <param name="command">The month, the reason and the adjustments.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The off-cycle run with its payslips, ready to approve.</returns>
    [HttpPost("runs/off-cycle")]
    [Authorize(Policy = PolicyNames.Payroll.Manage)]
    public async Task<ApiResponse<PayrollRunDetailDto>> CreateOffCycleRun([FromBody] CreateOffCycleRunCommand command, CancellationToken cancellationToken = default)
        => await _mediator.Send(command, cancellationToken);

    /// <summary>
    /// Approves a calculated payroll run.
    /// </summary>
    /// <param name="id">The payroll run ID.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The approved payroll run.</returns>
    [HttpPost("runs/{id:guid}/approve")]
    [Authorize(Policy = PolicyNames.Payroll.Approve)]
    public async Task<ApiResponse<PayrollRunDto>> ApproveRun(Guid id, CancellationToken cancellationToken = default)
        => await _mediator.Send(new ApprovePayrollRunCommand(id), cancellationToken);

    /// <summary>
    /// Cancels a payroll run that has not been paid, so the month can be run again.
    /// </summary>
    /// <param name="id">The payroll run ID.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>An API response with the payroll run.</returns>
    [HttpPost("runs/{id:guid}/cancel")]
    [Authorize(Policy = PolicyNames.Payroll.Manage)]
    public async Task<ApiResponse<PayrollRunDto>> CancelRun(Guid id, CancellationToken cancellationToken = default)
        => await _mediator.Send(new CancelPayrollRunCommand(id), cancellationToken);

    /// <summary>
    /// Disburses payment for an approved payroll run.
    /// </summary>
    /// <param name="id">The payroll run ID.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The disbursed payroll run.</returns>
    [HttpPost("runs/{id:guid}/disburse")]
    [Authorize(Policy = PolicyNames.Payroll.Disburse)]
    public async Task<ApiResponse<PayrollRunDto>> DisburseRun(Guid id, CancellationToken cancellationToken = default)
        => await _mediator.Send(new DisbursePayrollRunCommand(id), cancellationToken);

    /// <summary>
    /// Gets itemized breakdown details for a single payslip.
    /// </summary>
    /// <param name="id">The payslip ID.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The payslip details.</returns>
    [HttpGet("payslips/{id:guid}")]
    [Authorize(Policy = PolicyNames.Payroll.View)]
    public async Task<ApiResponse<PayslipDto>> GetPayslipById(Guid id, CancellationToken cancellationToken = default)
        => await _mediator.Send(new GetPayslipByIdQuery(id), cancellationToken);

    /// <summary>
    /// Retrieves all issued payslips for the authenticated employee.
    /// </summary>
    /// <param name="year">Optional calendar year filter.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>A list of payslips.</returns>
    [HttpGet("my-payslips")]
    [Authorize(Policy = PolicyNames.Payroll.Self)]
    public async Task<ApiResponse<IReadOnlyList<PayslipDto>>> GetMyPayslips([FromQuery] int? year = null, CancellationToken cancellationToken = default)
        => await _mediator.Send(new GetMyPayslipsQuery(year), cancellationToken);

    /// <summary>
    /// Downloads one of the authenticated employee's own payslips as a PDF, once its run is approved (FR-28.4).
    /// </summary>
    /// <param name="payslipId">The payslip ID.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The PDF file.</returns>
    [HttpGet("my-payslips/{payslipId:guid}/pdf")]
    [Authorize(Policy = PolicyNames.Payroll.Self)]
    public async Task<IActionResult> DownloadMyPayslipPdf(Guid payslipId, CancellationToken cancellationToken = default)
        => this.ToFileResult(await _mediator.Send(new DownloadMyPayslipPdfQuery(payslipId), cancellationToken));

    /// <summary>
    /// Computes earnings and statutory deductions for a draft payroll run.
    /// </summary>
    /// <param name="id">The payroll run ID.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>Processed payroll run status.</returns>
    [HttpPost("runs/{id:guid}/process")]
    [Authorize(Policy = PolicyNames.Payroll.Process)]
    public async Task<ApiResponse<PayrollRunDto>> ProcessRun(Guid id, CancellationToken cancellationToken = default)
        => await _mediator.Send(new ProcessPayrollRunCommand(id), cancellationToken);

    /// <summary>
    /// Downloads an employee's itemized payslip for a specific payroll run.
    /// </summary>
    /// <param name="id">The payroll run ID.</param>
    /// <param name="empId">The employee ID.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>Single employee payslip details.</returns>
    [HttpGet("runs/{id:guid}/payslips/{empId:guid}")]
    [Authorize(Policy = PolicyNames.Payroll.View)]
    public async Task<ApiResponse<PayslipDto>> GetEmployeeRunPayslip(Guid id, Guid empId, CancellationToken cancellationToken = default)
        => await _mediator.Send(new GetEmployeePayslipQuery(id, empId), cancellationToken);

    /// <summary>
    /// Downloads an employee's payslip of an approved or paid run as a PDF (FR-28.4).
    /// </summary>
    /// <param name="id">The payroll run ID.</param>
    /// <param name="empId">The employee ID.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The PDF file.</returns>
    [HttpGet("runs/{id:guid}/payslips/{empId:guid}/pdf")]
    [Authorize(Policy = PolicyNames.Payroll.View)]
    public async Task<IActionResult> DownloadEmployeePayslipPdf(Guid id, Guid empId, CancellationToken cancellationToken = default)
        => this.ToFileResult(await _mediator.Send(new DownloadPayslipPdfQuery(id, empId), cancellationToken));

    /// <summary>
    /// Downloads every payslip of an approved or paid run as print-ready pages in a ZIP (FR-28.4).
    /// </summary>
    /// <param name="id">The payroll run ID.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The ZIP file.</returns>
    [HttpGet("runs/{id:guid}/payslips/zip")]
    [Authorize(Policy = PolicyNames.Payroll.Export)]
    public async Task<IActionResult> DownloadRunPayslips(Guid id, CancellationToken cancellationToken = default)
        => this.ToFileResult(await _mediator.Send(new DownloadRunPayslipsQuery(id), cancellationToken));

    /// <summary>
    /// Exports bank payment disbursement file for a finalized payroll run.
    /// </summary>
    /// <param name="id">The payroll run ID.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>Bank payment disbursement file information.</returns>
    [HttpGet("runs/{id:guid}/disbursement")]
    [Authorize(Policy = PolicyNames.Payroll.Export)]
    public async Task<ApiResponse<PayrollDisbursementFileDto>> GetDisbursementFile(Guid id, CancellationToken cancellationToken = default)
        => await _mediator.Send(new GetPayrollDisbursementFileQuery(id), cancellationToken);

    /// <summary>
    /// Retrieves salary structure revision and assignment history for an employee.
    /// </summary>
    /// <param name="employeeId">The employee ID.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>A list of past and present salary assignments.</returns>
    [HttpGet("structures/history/{employeeId:guid}")]
    [HttpGet("/api/v1/salary-structures/history/{employeeId:guid}")]
    [Authorize(Policy = PolicyNames.Payroll.View)]
    public async Task<ApiResponse<IReadOnlyList<EmployeeSalaryAssignmentDto>>> GetSalaryStructureHistory(Guid employeeId, CancellationToken cancellationToken = default)
        => await _mediator.Send(new GetSalaryStructureHistoryQuery(employeeId), cancellationToken);

    #endregion

    #region Approval chain

    /// <summary>
    /// Gets the active company's payroll approval levels (FR-28.3) and the roles a level may use (those that may approve payroll).
    /// </summary>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The levels in order and the roles.</returns>
    [HttpGet("approval-levels")]
    [Authorize(Policy = PolicyNames.Payroll.View)]
    public async Task<ApiResponse<PayrollApprovalSetupDto>> GetApprovalLevels(CancellationToken cancellationToken = default)
        => await _mediator.Send(new GetPayrollApprovalLevelsQuery(), cancellationToken);

    /// <summary>
    /// Sets the active company's payroll approval levels, first to sign first (at most 5); an empty list removes them.
    /// </summary>
    /// <param name="command">The levels.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The saved levels and the roles.</returns>
    [HttpPut("approval-levels")]
    [Authorize(Policy = PolicyNames.Settings.Manage)]
    public async Task<ApiResponse<PayrollApprovalSetupDto>> SaveApprovalLevels([FromBody] SavePayrollApprovalLevelsCommand command,
        CancellationToken cancellationToken = default)
        => await _mediator.Send(command, cancellationToken);

    /// <summary>
    /// Gets where a run stands in the approval chain, whether the caller may sign it or send it back, and its history.
    /// </summary>
    /// <param name="id">The payroll run ID.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The run's approval.</returns>
    [HttpGet("runs/{id:guid}/approvals")]
    [Authorize(Policy = PolicyNames.Payroll.View)]
    public async Task<ApiResponse<PayrollRunApprovalsDto>> GetRunApprovals(Guid id, CancellationToken cancellationToken = default)
        => await _mediator.Send(new GetPayrollRunApprovalsQuery(id), cancellationToken);

    /// <summary>
    /// Sends a calculated run back with a reason: its signatures are cleared and the payroll team is told.
    /// </summary>
    /// <param name="id">The payroll run ID.</param>
    /// <param name="request">The reason.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The run's approval after sending it back.</returns>
    [HttpPost("runs/{id:guid}/send-back")]
    [Authorize(Policy = PolicyNames.Payroll.Approve)]
    public async Task<ApiResponse<PayrollRunApprovalsDto>> SendBackRun(Guid id, [FromBody] PayrollSendBackRequestDto request,
        CancellationToken cancellationToken = default)
        => await _mediator.Send(new SendBackPayrollRunCommand(id, request.Reason), cancellationToken);

    #endregion

    #region Consolidated

    /// <summary>
    /// Gets the payroll cost of every company the caller may see, month by month (FR-28.8): approved and paid runs only, with the employer's
    /// PF and ESI, and how many runs are not approved yet. Read-only; payroll is still run per company.
    /// </summary>
    /// <param name="query">The first and last month (yyyy-MM, at most 24 months; by default this financial year to the current month).</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The consolidated payroll.</returns>
    [HttpGet("consolidated")]
    [Authorize(Policy = PolicyNames.Payroll.View)]
    public async Task<ApiResponse<ConsolidatedPayrollDto>> GetConsolidated([FromQuery] GetConsolidatedPayrollQuery query, CancellationToken cancellationToken = default)
        => await _mediator.Send(query, cancellationToken);

    #endregion
}
