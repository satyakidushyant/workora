using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MediatR;
using Workora.API.Extensions;
using Workora.Application.Features.AuditLogs.DTOs;
using Workora.Application.Features.AuditLogs.Queries;
using Workora.Shared.Constants.Authorization;
using Workora.Shared.Responses;

namespace Workora.API.Controllers.v1;

/// <summary>
/// The organization's audit trail (every record added, changed or deleted, by whom, with the values before and after; secrets
/// masked) and its sign-in history. Only the current organization's rows are read. Needs <c>audit.view</c>.
/// </summary>
[ApiController]
[Route("api/v1/audit-logs")]
[Authorize(Policy = PolicyNames.Audit.View)]
public class AuditLogsController : ControllerBase
{
    private readonly IMediator _mediator;

    /// <summary>
    /// Initializes a new instance of the <see cref="AuditLogsController"/> class.
    /// </summary>
    /// <param name="mediator">The mediator instance.</param>
    public AuditLogsController(IMediator mediator)
    {
        _mediator = mediator;
    }

    #region Audit trail

    /// <summary>
    /// Gets a page of audit entries, newest first.
    /// </summary>
    /// <param name="query">From and to (India dates), record kind and id, action, person, search, the active company only, page and size (at most 100).</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The entries with their changed fields.</returns>
    [HttpGet]
    public async Task<ApiResponse<AuditLogPageDto>> GetAuditLogs([FromQuery] GetAuditLogsQuery query, CancellationToken cancellationToken = default)
        => await _mediator.Send(query, cancellationToken);

    /// <summary>
    /// Gets the record kinds, actions and people found in the audit log, for the filters.
    /// </summary>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The filter values.</returns>
    [HttpGet("options")]
    public async Task<ApiResponse<AuditOptionsDto>> GetOptions(CancellationToken cancellationToken = default)
        => await _mediator.Send(new GetAuditOptionsQuery(), cancellationToken);

    /// <summary>
    /// Downloads the matching entries (at most 10,000) as an Excel file.
    /// </summary>
    /// <param name="query">The same filters as the list.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The file, or the reason it cannot be made.</returns>
    [HttpGet("export")]
    public async Task<IActionResult> Export([FromQuery] ExportAuditLogsQuery query, CancellationToken cancellationToken = default)
        => this.ToFileResult(await _mediator.Send(query, cancellationToken));

    /// <summary>
    /// Gets one record's history, newest first (at most 200 entries).
    /// </summary>
    /// <param name="entityName">The record kind, e.g. Employee.</param>
    /// <param name="entityId">The record id.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The entries.</returns>
    [HttpGet("history/{entityName}/{entityId}")]
    public async Task<ApiResponse<IReadOnlyList<AuditLogDto>>> GetHistory(string entityName, string entityId, CancellationToken cancellationToken = default)
        => await _mediator.Send(new GetRecordHistoryQuery(entityName, entityId), cancellationToken);

    /// <summary>
    /// Gets one audit entry.
    /// </summary>
    /// <param name="id">The entry id.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The entry.</returns>
    [HttpGet("{id:int}")]
    public async Task<ApiResponse<AuditLogDto>> GetAuditLog(int id, CancellationToken cancellationToken = default)
        => await _mediator.Send(new GetAuditLogQuery(id), cancellationToken);

    #endregion

    #region Sign-ins

    /// <summary>
    /// Gets a page of sign-in attempts to the organization's accounts, newest first, with the failed count.
    /// </summary>
    /// <param name="query">From and to (India dates), success or failure, search (email or IP), page and size (at most 100).</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The attempts.</returns>
    [HttpGet("sign-ins")]
    public async Task<ApiResponse<SignInPageDto>> GetSignIns([FromQuery] GetSignInsQuery query, CancellationToken cancellationToken = default)
        => await _mediator.Send(query, cancellationToken);

    #endregion
}
