using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Workora.API.Filters;
using Workora.Application.Features.Compliance.Commands.TaxDeclarations;
using Workora.Application.Features.Compliance.DTOs;
using Workora.Application.Features.Compliance.Queries.StatutoryReturns;
using Workora.Application.Features.Compliance.Queries.TaxDeclarations;
using Workora.Application.Features.Compliance.Queries.TdsStatement;
using Workora.Shared.Constants;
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
    private readonly IMediator _mediator;

    /// <summary>
    /// Initializes a new instance of the <see cref="ComplianceController"/> class.
    /// </summary>
    public ComplianceController(IMediator mediator)
    {
        _mediator = mediator;
    }

    /// <summary>
    /// Gets the month's statutory dues (PF, ESI, PT, TDS) from the approved payroll, per employee and in total.
    /// </summary>
    [HttpGet("summary")]
    [Authorize(Policy = PolicyNames.Compliance.View)]
    public async Task<ApiResponse<StatutoryReportDto>> GetStatutoryReport([FromQuery] int month, [FromQuery] int year, [FromQuery] int? companyId, CancellationToken cancellationToken = default)
        => await _mediator.Send(new GetStatutoryReportQuery(month, year, companyId), cancellationToken);

    /// <summary>
    /// Generates the EPF ECR text file for the month.
    /// </summary>
    [HttpGet("epf/ecr")]
    [Authorize(Policy = PolicyNames.Compliance.Export)]
    public async Task<ApiResponse<StatutoryExportFileDto>> ExportEpfEcr([FromQuery] int month, [FromQuery] int year, [FromQuery] int? companyId, CancellationToken cancellationToken = default)
        => await _mediator.Send(new ExportStatutoryReturnQuery(StatutoryReturnKind.EpfEcr, month, year, companyId), cancellationToken);

    /// <summary>
    /// Generates the ESIC monthly contribution file for the month.
    /// </summary>
    [HttpGet("esic/monthly-return")]
    [Authorize(Policy = PolicyNames.Compliance.Export)]
    public async Task<ApiResponse<StatutoryExportFileDto>> ExportEsicReturn([FromQuery] int month, [FromQuery] int year, [FromQuery] int? companyId, CancellationToken cancellationToken = default)
        => await _mediator.Send(new ExportStatutoryReturnQuery(StatutoryReturnKind.EsicMonthly, month, year, companyId), cancellationToken);

    /// <summary>
    /// Generates the professional tax register for the month.
    /// </summary>
    [HttpGet("pt/return")]
    [Authorize(Policy = PolicyNames.Compliance.Export)]
    public async Task<ApiResponse<StatutoryExportFileDto>> ExportPtReturn([FromQuery] int month, [FromQuery] int year, [FromQuery] int? companyId, CancellationToken cancellationToken = default)
        => await _mediator.Send(new ExportStatutoryReturnQuery(StatutoryReturnKind.ProfessionalTax, month, year, companyId), cancellationToken);

    /// <summary>
    /// Lists the company's investment declarations for a tax year.
    /// </summary>
    [HttpGet("declarations")]
    [Authorize(Policy = PolicyNames.Compliance.View)]
    public async Task<ApiResponse<PagedResponse<TaxDeclarationDto>>> GetDeclarations([FromQuery] GetTaxDeclarationsListQuery query, CancellationToken cancellationToken = default)
        => await _mediator.Send(query, cancellationToken);

    /// <summary>
    /// Verifies a submitted declaration.
    /// </summary>
    [HttpPost("declarations/{id:int}/verify")]
    [Authorize(Policy = PolicyNames.Compliance.Manage)]
    public async Task<ApiResponse<TaxDeclarationDto>> VerifyDeclaration(int id, [FromBody] ReviewTaxDeclarationRequest? body, CancellationToken cancellationToken = default)
        => await _mediator.Send(new ReviewTaxDeclarationCommand(id, true, body?.Comments), cancellationToken);

    /// <summary>
    /// Sends a submitted declaration back to the employee with a comment.
    /// </summary>
    [HttpPost("declarations/{id:int}/reject")]
    [Authorize(Policy = PolicyNames.Compliance.Manage)]
    public async Task<ApiResponse<TaxDeclarationDto>> RejectDeclaration(int id, [FromBody] ReviewTaxDeclarationRequest? body, CancellationToken cancellationToken = default)
        => await _mediator.Send(new ReviewTaxDeclarationCommand(id, false, body?.Comments), cancellationToken);

    /// <summary>
    /// Gets the signed-in employee's declaration for a tax year.
    /// </summary>
    [HttpGet("declarations/mine")]
    [Authorize(Policy = PolicyNames.Payroll.Self)]
    public async Task<ApiResponse<MyTaxDeclarationDto>> GetMyDeclaration([FromQuery] int? financialYear, CancellationToken cancellationToken = default)
        => await _mediator.Send(new GetMyTaxDeclarationQuery(financialYear), cancellationToken);

    /// <summary>
    /// Submits or updates the signed-in employee's declaration.
    /// </summary>
    [HttpPut("declarations/mine")]
    [Authorize(Policy = PolicyNames.Payroll.Self)]
    public async Task<ApiResponse<TaxDeclarationDto>> SubmitMyDeclaration([FromBody] SubmitMyTaxDeclarationCommand command, CancellationToken cancellationToken = default)
        => await _mediator.Send(command, cancellationToken);

    /// <summary>
    /// Gets the signed-in employee's yearly salary and TDS statement.
    /// </summary>
    [HttpGet("tds-statement/mine")]
    [Authorize(Policy = PolicyNames.Payroll.Self)]
    public async Task<ApiResponse<TdsStatementDto>> GetMyTdsStatement([FromQuery] int? financialYear, CancellationToken cancellationToken = default)
        => await _mediator.Send(new GetTdsStatementQuery(null, financialYear), cancellationToken);

    /// <summary>
    /// Gets an employee's yearly salary and TDS statement.
    /// </summary>
    [HttpGet("tds-statement/{employeeId:int}")]
    [Authorize(Policy = PolicyNames.Compliance.View)]
    public async Task<ApiResponse<TdsStatementDto>> GetTdsStatement(int employeeId, [FromQuery] int? financialYear, CancellationToken cancellationToken = default)
        => await _mediator.Send(new GetTdsStatementQuery(employeeId, financialYear), cancellationToken);
}
