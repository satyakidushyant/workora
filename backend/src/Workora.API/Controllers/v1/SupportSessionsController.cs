using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Workora.Application.Features.Support.Commands;
using Workora.Application.Features.Support.DTOs;
using Workora.Shared.Constants.Authorization;
using Workora.Shared.Responses;

namespace Workora.API.Controllers.v1;

/// <summary>
/// Support sessions in the organization portal (FR-AC.5): Workora staff open an organization from the admin app.
/// </summary>
[ApiController]
[Route("api/v1/support-sessions")]
[Authorize(Policy = TenancyPermissions.Support)]
public class SupportSessionsController : ControllerBase
{
    private readonly IMediator _mediator;

    /// <summary>
    /// Initializes a new instance of the <see cref="SupportSessionsController"/> class.
    /// </summary>
    public SupportSessionsController(IMediator mediator)
    {
        _mediator = mediator;
    }

    /// <summary>
    /// Makes a one-time code, valid for 60 seconds, that opens the organization in the portal. The reason is at least
    /// 5 characters; <c>allowChanges</c> needs <c>superadmin.tenant.write</c>.
    /// </summary>
    [HttpPost("handoff")]
    public async Task<ApiResponse<SupportHandoffDto>> CreateHandoff([FromBody] CreateSupportHandoffCommand command, CancellationToken cancellationToken = default)
        => await _mediator.Send(command, cancellationToken);
}
