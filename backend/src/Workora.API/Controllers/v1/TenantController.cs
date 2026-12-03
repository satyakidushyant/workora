using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MediatR;
using Workora.API.Extensions;
using Workora.Application.Features.Tenancy.Commands;
using Workora.Application.Features.Tenancy.DTOs;
using Workora.Application.Features.Tenancy.Queries;
using Workora.Shared.Constants.Authorization;
using Workora.Shared.Constants.Infrastructure;
using Workora.Shared.Responses;

namespace Workora.API.Controllers.v1;

/// <summary>
/// The current organization (tenant): profile, plan, usage and support access history.
/// </summary>
[ApiController]
[Route("api/v1/tenant")]
public class TenantController : ControllerBase
{
    private readonly IMediator _mediator;

    /// <summary>
    /// Initializes a new instance of the <see cref="TenantController"/> class.
    /// </summary>
    /// <param name="mediator">The mediator instance.</param>
    public TenantController(IMediator mediator)
    {
        _mediator = mediator;
    }

    #region Organization
    /// <summary>
    /// Gets the organization profile, plan, seats, companies and modules.
    /// </summary>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>An API response with the organization.</returns>
    [HttpGet]
    [Authorize(Policy = PolicyNames.Billing.View)]
    public async Task<ApiResponse<TenantProfileDto>> Get(CancellationToken cancellationToken = default)
        => await _mediator.Send(new GetMyTenantQuery(), cancellationToken);

    /// <summary>
    /// Updates the organization profile.
    /// </summary>
    /// <param name="command">The organization details.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>An API response with the organization.</returns>
    [HttpPut]
    [Authorize(Policy = PolicyNames.Tenant.Manage)]
    public async Task<ApiResponse<TenantProfileDto>> Update([FromBody] UpdateMyTenantCommand command, CancellationToken cancellationToken = default)
        => await _mediator.Send(command, cancellationToken);

    /// <summary>
    /// Lists platform support access to this organization.
    /// </summary>
    /// <param name="pageNumber">The page number.</param>
    /// <param name="pageSize">The page size.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>An API response with a page of support access entries.</returns>
    [HttpGet("support-access-log")]
    [Authorize(Policy = PolicyNames.Tenant.Manage)]
    public async Task<ApiResponse<PagedResponse<SupportAccessLogDto>>> GetSupportAccessLog([FromQuery] int pageNumber = 1, [FromQuery] int pageSize = 20, CancellationToken cancellationToken = default)
        => await _mediator.Send(new GetSupportAccessLogQuery(pageNumber, pageSize), cancellationToken);

    /// <summary>
    /// Downloads every record of the organization as a ZIP of CSV files.
    /// </summary>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The file.</returns>
    [HttpGet("export")]
    [Authorize(Policy = PolicyNames.Tenant.Manage)]
    [ProducesResponseType(typeof(FileResult), StatusCodes.Status200OK, ContentTypes.Zip)]
    public async Task<IActionResult> Export(CancellationToken cancellationToken = default)
        => TenantExportResult.From(await _mediator.Send(new ExportMyTenantDataQuery(), cancellationToken));

    #endregion
}
