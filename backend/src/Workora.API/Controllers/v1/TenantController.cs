using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Workora.Application.Features.Tenancy;
using Workora.Application.Features.Tenancy.Commands;
using Workora.Application.Features.Tenancy.DTOs;
using Workora.Application.Features.Tenancy.Queries;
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
    [Authorize(Policy = "billing.view")]
    public async Task<ApiResponse<TenantProfileDto>> Get()
        => await _mediator.Send(new GetMyTenantQuery());

    /// <summary>Updates the organization profile.</summary>
    [HttpPut]
    [Authorize(Policy = "tenant.manage")]
    public async Task<ApiResponse<TenantProfileDto>> Update([FromBody] UpdateMyTenantCommand command)
        => await _mediator.Send(command);

    /// <summary>Lists platform support access to this organization.</summary>
    [HttpGet("support-access-log")]
    [Authorize(Policy = "tenant.manage")]
    public async Task<ApiResponse<PagedResponse<SupportAccessLogDto>>> GetSupportAccessLog([FromQuery] int pageNumber = 1, [FromQuery] int pageSize = 20)
        => await _mediator.Send(new GetSupportAccessLogQuery(pageNumber, pageSize));

    /// <summary>Downloads every record of the organization as a ZIP of CSV files.</summary>
    [HttpGet("export")]
    [Authorize(Policy = "tenant.manage")]
    public async Task<IActionResult> Export()
        => Workora.API.Extensions.TenantExportResult.From(await _mediator.Send(new ExportMyTenantDataQuery()));
}
