using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MediatR;
using Workora.Application.Features.AuditLogs.DTOs;
using Workora.Application.Features.AuditLogs.Queries;
using Workora.Shared.Constants.Authorization;
using Workora.Shared.Responses;

namespace Workora.API.Controllers.v1;

/// <summary>
/// Controller for querying system-wide audit trail logs.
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

    #region Audit logs
    /// <summary>
    /// Queries the immutable system audit trail with filtering criteria.
    /// </summary>
    /// <param name="query">Filter parameters.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>A paginated list of audit records.</returns>
    [HttpGet]
    public async Task<ApiResponse<PagedResponse<AuditLogDto>>> GetAuditLogs([FromQuery] GetAuditLogsListQuery query, CancellationToken cancellationToken = default)
        => await _mediator.Send(query, cancellationToken);

    /// <summary>
    /// Gets entity-specific change history logs.
    /// </summary>
    /// <param name="entity">Target entity name (e.g. Employee, PayrollRun).</param>
    /// <param name="id">Target entity ID.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>List of audit log change entries.</returns>
    [HttpGet("{entity}/{id:int}")]
    public async Task<ApiResponse<IReadOnlyList<AuditLogDto>>> GetEntityAuditLogs(string entity, int id, CancellationToken cancellationToken = default)
        => await _mediator.Send(new GetEntityAuditLogsQuery(entity, id), cancellationToken);

    /// <summary>
    /// Exports audit log records as a CSV file.
    /// </summary>
    /// <param name="companyId">Company identifier.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>CSV file download URL.</returns>
    [HttpGet("export")]
    public async Task<ApiResponse<string>> ExportAuditLogs([FromQuery] int companyId, CancellationToken cancellationToken = default)
        => await _mediator.Send(new ExportAuditLogsQuery(companyId), cancellationToken);

    #endregion
}
