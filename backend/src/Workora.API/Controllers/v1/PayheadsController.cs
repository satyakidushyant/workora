using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Workora.API.Filters;
using Workora.Application.Features.Payheads.Commands;
using Workora.Application.Features.Payheads.DTOs;
using Workora.Application.Features.Payheads.Queries;
using Workora.Shared.Constants.Authorization;
using Workora.Shared.Responses;

namespace Workora.API.Controllers.v1;

/// <summary>
/// The active company's payheads: the earnings and deductions salary structures are built from.
/// </summary>
[ApiController]
[Route("api/v1/payheads")]
[RequiresModule(ModuleCodes.Payroll)]
public class PayheadsController : ControllerBase
{
    private readonly IMediator _mediator;

    /// <summary>
    /// Initializes a new instance of the <see cref="PayheadsController"/> class.
    /// </summary>
    /// <param name="mediator">The mediator instance.</param>
    public PayheadsController(IMediator mediator)
    {
        _mediator = mediator;
    }

    #region Payheads
    /// <summary>
    /// Lists the active company's payheads, in use or not, with how many salary structures use each.
    /// </summary>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The payheads, whether the caller may change them and the number of usual payheads not added yet.</returns>
    [HttpGet]
    [Authorize(Policy = PolicyNames.Payroll.Manage)]
    public async Task<ApiResponse<PayheadListDto>> GetPayheads(CancellationToken cancellationToken = default)
        => await _mediator.Send(new GetPayheadsQuery(), cancellationToken);

    /// <summary>
    /// Adds a payhead to the active company.
    /// </summary>
    /// <param name="command">The payhead.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The added payhead.</returns>
    [HttpPost]
    [Authorize(Policy = PolicyNames.Payroll.Manage)]
    public async Task<ApiResponse<PayheadDto>> CreatePayhead([FromBody] CreatePayheadCommand command, CancellationToken cancellationToken = default)
        => await _mediator.Send(command, cancellationToken);

    /// <summary>
    /// Adds the usual payheads (HRA, conveyance, PF, ESI, PT, TDS...) the active company does not have yet.
    /// </summary>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The payheads after adding.</returns>
    [HttpPost("defaults")]
    [Authorize(Policy = PolicyNames.Payroll.Manage)]
    public async Task<ApiResponse<PayheadListDto>> AddDefaults(CancellationToken cancellationToken = default)
        => await _mediator.Send(new AddDefaultPayheadsCommand(), cancellationToken);

    /// <summary>
    /// Changes a payhead; its code only while no salary structure uses it. Structures already built keep their own lines.
    /// </summary>
    /// <param name="id">The payhead ID.</param>
    /// <param name="command">The changed payhead.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The saved payhead.</returns>
    [HttpPut("{id:guid}")]
    [Authorize(Policy = PolicyNames.Payroll.Manage)]
    public async Task<ApiResponse<PayheadDto>> UpdatePayhead(Guid id, [FromBody] UpdatePayheadCommand command, CancellationToken cancellationToken = default)
        => await _mediator.Send(command with { Id = id }, cancellationToken);

    /// <summary>
    /// Offers a payhead for new salary structures again, or stops offering it.
    /// </summary>
    /// <param name="id">The payhead ID.</param>
    /// <param name="request">Whether it is offered.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The payhead.</returns>
    [HttpPatch("{id:guid}/active")]
    [Authorize(Policy = PolicyNames.Payroll.Manage)]
    public async Task<ApiResponse<PayheadDto>> SetActive(Guid id, [FromBody] SetPayheadActiveRequest request, CancellationToken cancellationToken = default)
        => await _mediator.Send(new SetPayheadActiveCommand(id, request.IsActive), cancellationToken);

    /// <summary>
    /// Removes a payhead no salary structure uses.
    /// </summary>
    /// <param name="id">The payhead ID.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>True when removed.</returns>
    [HttpDelete("{id:guid}")]
    [Authorize(Policy = PolicyNames.Payroll.Manage)]
    public async Task<ApiResponse<bool>> DeletePayhead(Guid id, CancellationToken cancellationToken = default)
        => await _mediator.Send(new DeletePayheadCommand(id), cancellationToken);

    #endregion
}
