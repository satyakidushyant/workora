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
    public TenantController(IMediator mediator)
    {
        _mediator = mediator;
    }

    /// <summary>Gets the organization profile, plan, seats, companies and modules.</summary>
    [HttpGet]
    [Authorize(Policy = PolicyNames.Billing.View)]
    public async Task<ApiResponse<TenantProfileDto>> Get(CancellationToken cancellationToken = default)
        => await _mediator.Send(new GetMyTenantQuery(), cancellationToken);

    /// <summary>Updates the organization profile.</summary>
    [HttpPut]
    [Authorize(Policy = PolicyNames.Tenant.Manage)]
    public async Task<ApiResponse<TenantProfileDto>> Update([FromBody] UpdateMyTenantCommand command, CancellationToken cancellationToken = default)
        => await _mediator.Send(command, cancellationToken);

    /// <summary>Lists platform support access to this organization.</summary>
    [HttpGet("support-access-log")]
    [Authorize(Policy = PolicyNames.Tenant.Manage)]
    public async Task<ApiResponse<PagedResponse<SupportAccessLogDto>>> GetSupportAccessLog([FromQuery] int pageNumber = 1, [FromQuery] int pageSize = 20, CancellationToken cancellationToken = default)
        => await _mediator.Send(new GetSupportAccessLogQuery(pageNumber, pageSize), cancellationToken);

    /// <summary>Downloads every record of the organization as a ZIP of CSV files.</summary>
    [HttpGet("export")]
    [Authorize(Policy = PolicyNames.Tenant.Manage)]
    [ProducesResponseType(typeof(FileResult), StatusCodes.Status200OK, ContentTypes.Zip)]
    public async Task<IActionResult> Export(CancellationToken cancellationToken = default)
        => TenantExportResult.From(await _mediator.Send(new ExportMyTenantDataQuery(), cancellationToken));
}
