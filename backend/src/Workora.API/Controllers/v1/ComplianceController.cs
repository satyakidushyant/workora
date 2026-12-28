using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MediatR;
using Workora.API.Extensions;
using Workora.API.Filters;
using Workora.API.Models;
using Workora.Application.Features.Compliance.Commands;
using Workora.Application.Features.Compliance.DTOs;
using Workora.Application.Features.Compliance.Queries;
using Workora.Domain.Enums;
using Workora.Shared.Constants.Authorization;
using Workora.Shared.Constants.Domain;
using Workora.Shared.Constants.Infrastructure;
using Workora.Shared.Responses;

namespace Workora.API.Controllers.v1;

/// <summary>
/// Statutory returns (EPF, ESIC, PT), investment declarations and TDS statements.
/// </summary>
[ApiController]
[Route("api/v1/compliance")]
[RequiresModule(ModuleCodes.Compliance)]
public class ComplianceController : ControllerBase
{
    private const long MaxProofRequestBytes = TaxDeclarationLimits.ProofMaxBytes + (1024 * 1024);

    private readonly IMediator _mediator;

    /// <summary>
    /// Initializes a new instance of the <see cref="ComplianceController"/> class.
    /// </summary>
    /// <param name="mediator">The mediator instance.</param>
    public ComplianceController(IMediator mediator)
    {
        _mediator = mediator;
    }

    #region Statutory returns
    /// <summary>
    /// Gets the month's statutory dues (PF, ESI, PT, TDS) from the approved payroll, per employee and in total.
    /// </summary>
    /// <param name="month">The month (1-12).</param>
    /// <param name="year">The year.</param>
    /// <param name="companyId">The company (defaults to the active company).</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>An API response with the statutory report.</returns>
    [HttpGet("summary")]
    [Authorize(Policy = PolicyNames.Compliance.View)]
    public async Task<ApiResponse<StatutoryReportDto>> GetStatutoryReport([FromQuery] int month, [FromQuery] int year, [FromQuery] Guid? companyId, CancellationToken cancellationToken = default)
        => await _mediator.Send(new GetStatutoryReportQuery(month, year, companyId), cancellationToken);

    /// <summary>
    /// Generates the EPF ECR text file for the month.
    /// </summary>
    /// <param name="month">The month (1-12).</param>
    /// <param name="year">The year.</param>
    /// <param name="companyId">The company (defaults to the active company).</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>An API response with the return file.</returns>
    [HttpGet("epf/ecr")]
    [Authorize(Policy = PolicyNames.Compliance.Export)]
    public async Task<ApiResponse<StatutoryExportFileDto>> ExportEpfEcr([FromQuery] int month, [FromQuery] int year, [FromQuery] Guid? companyId, CancellationToken cancellationToken = default)
        => await _mediator.Send(new ExportStatutoryReturnQuery(StatutoryReturnKind.EpfEcr, month, year, companyId), cancellationToken);

    /// <summary>
    /// Generates the ESIC monthly contribution file for the month.
    /// </summary>
    /// <param name="month">The month (1-12).</param>
    /// <param name="year">The year.</param>
    /// <param name="companyId">The company (defaults to the active company).</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>An API response with the return file.</returns>
    [HttpGet("esic/monthly-return")]
    [Authorize(Policy = PolicyNames.Compliance.Export)]
    public async Task<ApiResponse<StatutoryExportFileDto>> ExportEsicReturn([FromQuery] int month, [FromQuery] int year, [FromQuery] Guid? companyId, CancellationToken cancellationToken = default)
        => await _mediator.Send(new ExportStatutoryReturnQuery(StatutoryReturnKind.EsicMonthly, month, year, companyId), cancellationToken);

    /// <summary>
    /// Generates the professional tax register for the month.
    /// </summary>
    /// <param name="month">The month (1-12).</param>
    /// <param name="year">The year.</param>
    /// <param name="companyId">The company (defaults to the active company).</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>An API response with the return file.</returns>
    [HttpGet("pt/return")]
    [Authorize(Policy = PolicyNames.Compliance.Export)]
    public async Task<ApiResponse<StatutoryExportFileDto>> ExportPtReturn([FromQuery] int month, [FromQuery] int year, [FromQuery] Guid? companyId, CancellationToken cancellationToken = default)
        => await _mediator.Send(new ExportStatutoryReturnQuery(StatutoryReturnKind.ProfessionalTax, month, year, companyId), cancellationToken);

    #endregion

    #region Tax declarations
    /// <summary>
    /// Lists the company's investment declarations for a tax year.
    /// </summary>
    /// <param name="query">The filters and page.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>An API response with a page of declarations.</returns>
    [HttpGet("declarations")]
    [Authorize(Policy = PolicyNames.Compliance.View)]
    public async Task<ApiResponse<PagedResponse<TaxDeclarationDto>>> GetDeclarations([FromQuery] GetTaxDeclarationsListQuery query, CancellationToken cancellationToken = default)
        => await _mediator.Send(query, cancellationToken);

    /// <summary>
    /// Verifies a submitted declaration.
    /// </summary>
    /// <param name="id">The declaration ID.</param>
    /// <param name="body">The verified amounts and remarks.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>An API response with the declaration.</returns>
    [HttpPost("declarations/{id:guid}/verify")]
    [Authorize(Policy = PolicyNames.Compliance.Manage)]
    public async Task<ApiResponse<TaxDeclarationDto>> VerifyDeclaration(Guid id, [FromBody] ReviewTaxDeclarationRequest? body, CancellationToken cancellationToken = default)
        => await _mediator.Send(new ReviewTaxDeclarationCommand(id, true, body?.Comments), cancellationToken);

    /// <summary>
    /// Sends a submitted declaration back to the employee with a comment.
    /// </summary>
    /// <param name="id">The declaration ID.</param>
    /// <param name="body">The verified amounts and remarks.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>An API response with the declaration.</returns>
    [HttpPost("declarations/{id:guid}/reject")]
    [Authorize(Policy = PolicyNames.Compliance.Manage)]
    public async Task<ApiResponse<TaxDeclarationDto>> RejectDeclaration(Guid id, [FromBody] ReviewTaxDeclarationRequest? body, CancellationToken cancellationToken = default)
        => await _mediator.Send(new ReviewTaxDeclarationCommand(id, false, body?.Comments), cancellationToken);

    /// <summary>
    /// Gets the signed-in employee's declaration for a tax year.
    /// </summary>
    /// <param name="financialYear">The financial year it starts in (defaults to the current one).</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>An API response with the caller's declaration.</returns>
    [HttpGet("declarations/mine")]
    [Authorize(Policy = PolicyNames.Payroll.Self)]
    public async Task<ApiResponse<MyTaxDeclarationDto>> GetMyDeclaration([FromQuery] int? financialYear, CancellationToken cancellationToken = default)
        => await _mediator.Send(new GetMyTaxDeclarationQuery(financialYear), cancellationToken);

    /// <summary>
    /// Submits or updates the signed-in employee's declaration.
    /// </summary>
    /// <param name="command">The declared amounts.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>An API response with the declaration.</returns>
    [HttpPut("declarations/mine")]
    [Authorize(Policy = PolicyNames.Payroll.Self)]
    public async Task<ApiResponse<TaxDeclarationDto>> SubmitMyDeclaration([FromBody] SubmitMyTaxDeclarationCommand command, CancellationToken cancellationToken = default)
        => await _mediator.Send(command, cancellationToken);

    #endregion

    #region Tax proofs
    /// <summary>
    /// Uploads a proof for a declared section of the signed-in employee's old-regime declaration, while proof checking is open
    /// (FR-29.5). The type is checked from the file's bytes.
    /// </summary>
    /// <param name="form">The file, the year, the section, the amount and what it is.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The declaration with its proofs.</returns>
    [HttpPost("declarations/mine/proofs")]
    [Authorize(Policy = PolicyNames.Payroll.Self)]
    [Consumes("multipart/form-data")]
    [RequestSizeLimit(MaxProofRequestBytes)]
    [RequestFormLimits(MultipartBodyLengthLimit = MaxProofRequestBytes)]
    public async Task<ApiResponse<TaxDeclarationDto>> AddMyProof([FromForm] TaxProofForm form, CancellationToken cancellationToken = default)
        => await _mediator.Send(new AddMyTaxProofCommand(form.FinancialYearStart, form.Section, form.Amount, form.Description, form.File.ToUploadedFile()),
            cancellationToken);

    /// <summary>
    /// Takes back one of the signed-in employee's proofs that Finance has not checked yet.
    /// </summary>
    /// <param name="proofId">The proof.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The declaration with its proofs.</returns>
    [HttpDelete("declarations/mine/proofs/{proofId:guid}")]
    [Authorize(Policy = PolicyNames.Payroll.Self)]
    public async Task<ApiResponse<TaxDeclarationDto>> DeleteMyProof(Guid proofId, CancellationToken cancellationToken = default)
        => await _mediator.Send(new DeleteMyTaxProofCommand(proofId), cancellationToken);

    /// <summary>
    /// Downloads one of the signed-in employee's own proof files.
    /// </summary>
    /// <param name="proofId">The proof.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The file.</returns>
    [HttpGet("declarations/mine/proofs/{proofId:guid}/file")]
    [Authorize(Policy = PolicyNames.Payroll.Self)]
    [ProducesResponseType(typeof(FileResult), StatusCodes.Status200OK, ContentTypes.Pdf, ContentTypes.Png, ContentTypes.Jpeg)]
    public async Task<IActionResult> GetMyProofFile(Guid proofId, CancellationToken cancellationToken = default)
        => this.ToFileResult(await _mediator.Send(new GetMyTaxProofFileQuery(proofId), cancellationToken));

    /// <summary>
    /// Downloads a proof file of a declaration in the company.
    /// </summary>
    /// <param name="id">The declaration.</param>
    /// <param name="proofId">The proof.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The file.</returns>
    [HttpGet("declarations/{id:guid}/proofs/{proofId:guid}/file")]
    [Authorize(Policy = PolicyNames.Compliance.View)]
    [ProducesResponseType(typeof(FileResult), StatusCodes.Status200OK, ContentTypes.Pdf, ContentTypes.Png, ContentTypes.Jpeg)]
    public async Task<IActionResult> GetProofFile(Guid id, Guid proofId, CancellationToken cancellationToken = default)
        => this.ToFileResult(await _mediator.Send(new GetTaxProofFileQuery(id, proofId), cancellationToken));

    /// <summary>
    /// Reopens a verified declaration so the employee can change it (a new rent city, pay from an earlier employer), which they are told.
    /// </summary>
    /// <param name="id">The declaration.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The declaration.</returns>
    [HttpPost("declarations/{id:guid}/reopen")]
    [Authorize(Policy = PolicyNames.Compliance.Manage)]
    public async Task<ApiResponse<TaxDeclarationDto>> ReopenDeclaration(Guid id, CancellationToken cancellationToken = default)
        => await _mediator.Send(new ReopenTaxDeclarationCommand(id), cancellationToken);

    /// <summary>
    /// Verifies a proof. Nobody checks their own.
    /// </summary>
    /// <param name="id">The declaration.</param>
    /// <param name="proofId">The proof.</param>
    /// <param name="body">An optional comment.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The declaration with its proofs.</returns>
    [HttpPost("declarations/{id:guid}/proofs/{proofId:guid}/verify")]
    [Authorize(Policy = PolicyNames.Compliance.Manage)]
    public async Task<ApiResponse<TaxDeclarationDto>> VerifyProof(Guid id, Guid proofId, [FromBody] ReviewTaxDeclarationRequest? body, CancellationToken cancellationToken = default)
        => await _mediator.Send(new ReviewTaxProofCommand(id, proofId, true, body?.Comments), cancellationToken);

    /// <summary>
    /// Rejects a proof with the reason, which the employee is told.
    /// </summary>
    /// <param name="id">The declaration.</param>
    /// <param name="proofId">The proof.</param>
    /// <param name="body">Why it is not accepted.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The declaration with its proofs.</returns>
    [HttpPost("declarations/{id:guid}/proofs/{proofId:guid}/reject")]
    [Authorize(Policy = PolicyNames.Compliance.Manage)]
    public async Task<ApiResponse<TaxDeclarationDto>> RejectProof(Guid id, Guid proofId, [FromBody] ReviewTaxDeclarationRequest? body, CancellationToken cancellationToken = default)
        => await _mediator.Send(new ReviewTaxProofCommand(id, proofId, false, body?.Comments), cancellationToken);

    /// <summary>
    /// Closes proof checking of a verified declaration once every proof is checked; tax then follows the verified proofs.
    /// </summary>
    /// <param name="id">The declaration.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The declaration with its proofs.</returns>
    [HttpPost("declarations/{id:guid}/proofs/close")]
    [Authorize(Policy = PolicyNames.Compliance.Manage)]
    public async Task<ApiResponse<TaxDeclarationDto>> CloseProofs(Guid id, CancellationToken cancellationToken = default)
        => await _mediator.Send(new SetTaxProofsClosedCommand(id, true), cancellationToken);

    /// <summary>
    /// Opens proof checking again; tax follows the declared amounts until it is closed.
    /// </summary>
    /// <param name="id">The declaration.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The declaration with its proofs.</returns>
    [HttpPost("declarations/{id:guid}/proofs/reopen")]
    [Authorize(Policy = PolicyNames.Compliance.Manage)]
    public async Task<ApiResponse<TaxDeclarationDto>> ReopenProofs(Guid id, CancellationToken cancellationToken = default)
        => await _mediator.Send(new SetTaxProofsClosedCommand(id, false), cancellationToken);

    #endregion

    #region TDS statement
    /// <summary>
    /// Gets the signed-in employee's yearly salary and TDS statement.
    /// </summary>
    /// <param name="financialYear">The financial year it starts in (defaults to the current one).</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>An API response with the TDS statement.</returns>
    [HttpGet("tds-statement/mine")]
    [Authorize(Policy = PolicyNames.Payroll.Self)]
    public async Task<ApiResponse<TdsStatementDto>> GetMyTdsStatement([FromQuery] int? financialYear, CancellationToken cancellationToken = default)
        => await _mediator.Send(new GetTdsStatementQuery(null, financialYear), cancellationToken);

    /// <summary>
    /// Gets an employee's yearly salary and TDS statement.
    /// </summary>
    /// <param name="employeeId">The employee ID.</param>
    /// <param name="financialYear">The financial year it starts in (defaults to the current one).</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>An API response with the TDS statement.</returns>
    [HttpGet("tds-statement/{employeeId:guid}")]
    [Authorize(Policy = PolicyNames.Compliance.View)]
    public async Task<ApiResponse<TdsStatementDto>> GetTdsStatement(Guid employeeId, [FromQuery] int? financialYear, CancellationToken cancellationToken = default)
        => await _mediator.Send(new GetTdsStatementQuery(employeeId, financialYear), cancellationToken);

    /// <summary>
    /// Downloads the signed-in employee's working copy of Form 16 (Form 130 from 2026-27) as a PDF.
    /// </summary>
    /// <param name="financialYear">The financial year it starts in (defaults to the current one).</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The PDF, or an API response saying why not.</returns>
    [HttpGet("form16/mine")]
    [Authorize(Policy = PolicyNames.Payroll.Self)]
    public async Task<IActionResult> DownloadMyForm16([FromQuery] int? financialYear, CancellationToken cancellationToken = default)
        => this.ToFileResult(await _mediator.Send(new DownloadForm16Query(null, financialYear), cancellationToken));

    /// <summary>
    /// Downloads an employee's working copy of Form 16 (Form 130 from 2026-27) as a PDF.
    /// </summary>
    /// <param name="employeeId">The employee ID.</param>
    /// <param name="financialYear">The financial year it starts in (defaults to the current one).</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The PDF, or an API response saying why not.</returns>
    [HttpGet("form16/{employeeId:guid}")]
    [Authorize(Policy = PolicyNames.Compliance.Export)]
    public async Task<IActionResult> DownloadForm16(Guid employeeId, [FromQuery] int? financialYear, CancellationToken cancellationToken = default)
        => this.ToFileResult(await _mediator.Send(new DownloadForm16Query(employeeId, financialYear), cancellationToken));

    #endregion

    #region Gratuity and bonus
    /// <summary>
    /// Gets the active company's gratuity provision: each employee in service on the date with completed service,
    /// counted years, monthly basic and gratuity, and whether five years are completed.
    /// </summary>
    /// <param name="asOf">The date (defaults to today).</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>An API response with the gratuity report.</returns>
    [HttpGet("gratuity")]
    [Authorize(Policy = PolicyNames.Compliance.View)]
    public async Task<ApiResponse<GratuityReportDto>> GetGratuityReport([FromQuery] DateOnly? asOf, CancellationToken cancellationToken = default)
        => await _mediator.Send(new GetGratuityReportQuery(asOf), cancellationToken);

    /// <summary>
    /// Gets the active company's statutory bonus for a financial year from its approved payslips.
    /// </summary>
    /// <param name="financialYear">The year the financial year starts in.</param>
    /// <param name="rate">The bonus rate in percent, 8.33 to 20.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>An API response with the bonus report.</returns>
    [HttpGet("bonus")]
    [Authorize(Policy = PolicyNames.Compliance.View)]
    public async Task<ApiResponse<BonusReportDto>> GetBonusReport([FromQuery] int financialYear, [FromQuery] decimal rate, CancellationToken cancellationToken = default)
        => await _mediator.Send(new GetBonusReportQuery(financialYear, rate), cancellationToken);

    #endregion
}
