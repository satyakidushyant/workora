using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MediatR;
using Workora.API.Filters;
using Workora.Application.Features.Designations.Commands;
using Workora.Application.Features.Designations.DTOs;
using Workora.Application.Features.Designations.Queries;
using Workora.Shared.Constants.Authorization;
using Workora.Shared.Responses;

namespace Workora.API.Controllers.v1;

/// <summary>
/// Controller for managing job designations and titles.
/// </summary>
[ApiController]
[Route("api/v1/designations")]
[RequiresModule(ModuleCodes.Designations)]
public class DesignationsController : ControllerBase
{
    private readonly IMediator _mediator;

    /// <summary>
    /// Initializes a new instance of the <see cref="DesignationsController"/> class.
    /// </summary>
    /// <param name="mediator">The mediator instance.</param>
    public DesignationsController(IMediator mediator)
    {
        _mediator = mediator;
    }

    #region Designations
    /// <summary>
    /// Gets a paginated list of designations.
    /// </summary>
    /// <param name="query">The query parameters.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>A paginated list of designations.</returns>
    [HttpGet]
    [Authorize(Policy = PolicyNames.Designations.View)]
    public async Task<ApiResponse<PagedResponse<DesignationDto>>> GetDesignations([FromQuery] GetDesignationsListQuery query, CancellationToken cancellationToken = default)
        => await _mediator.Send(query, cancellationToken);

    /// <summary>
    /// Gets detailed information for a single designation.
    /// </summary>
    /// <param name="id">The designation ID.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The designation details.</returns>
    [HttpGet("{id:guid}")]
    [Authorize(Policy = PolicyNames.Designations.View)]
    public async Task<ApiResponse<DesignationDto>> GetDesignationById(Guid id, CancellationToken cancellationToken = default)
        => await _mediator.Send(new GetDesignationByIdQuery(id), cancellationToken);

    /// <summary>
    /// Creates a new designation.
    /// </summary>
    /// <param name="command">The create designation command payload.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The newly created designation.</returns>
    [HttpPost]
    [Authorize(Policy = PolicyNames.Designations.Create)]
    public async Task<ApiResponse<DesignationDto>> CreateDesignation([FromBody] CreateDesignationCommand command, CancellationToken cancellationToken = default)
        => await _mediator.Send(command, cancellationToken);

    /// <summary>
    /// Updates an existing designation.
    /// </summary>
    /// <param name="id">The designation ID.</param>
    /// <param name="command">The update designation command payload.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The updated designation.</returns>
    [HttpPut("{id:guid}")]
    [Authorize(Policy = PolicyNames.Designations.Update)]
    public async Task<ApiResponse<DesignationDto>> UpdateDesignation(Guid id, [FromBody] UpdateDesignationCommand command, CancellationToken cancellationToken = default)
        => await _mediator.Send(command with { Id = id }, cancellationToken);

    /// <summary>
    /// Deletes a designation.
    /// </summary>
    /// <param name="id">The designation ID.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>A confirmation response.</returns>
    [HttpDelete("{id:guid}")]
    [Authorize(Policy = PolicyNames.Designations.Delete)]
    public async Task<ApiResponse<bool>> DeleteDesignation(Guid id, CancellationToken cancellationToken = default)
        => await _mediator.Send(new DeleteDesignationCommand(id), cancellationToken);

    #endregion
}
