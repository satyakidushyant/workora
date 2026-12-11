using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MediatR;
using Workora.API.Filters;
using Workora.Application.Features.Branches.Commands;
using Workora.Application.Features.Branches.DTOs;
using Workora.Application.Features.Branches.Queries;
using Workora.Shared.Constants.Authorization;
using Workora.Shared.Responses;

namespace Workora.API.Controllers.v1;

/// <summary>
/// Controller for managing company branches and office locations.
/// </summary>
[ApiController]
[Route("api/v1/branches")]
[RequiresModule(ModuleCodes.Branches)]
public class BranchesController : ControllerBase
{
    private readonly IMediator _mediator;

    /// <summary>
    /// Initializes a new instance of the <see cref="BranchesController"/> class.
    /// </summary>
    /// <param name="mediator">The mediator instance.</param>
    public BranchesController(IMediator mediator)
    {
        _mediator = mediator;
    }

    #region Branches
    /// <summary>
    /// Gets a paginated list of branches.
    /// </summary>
    /// <param name="query">The search and pagination query parameters.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>A paginated list of branches.</returns>
    [HttpGet]
    [Authorize(Policy = PolicyNames.Branches.View)]
    public async Task<ApiResponse<PagedResponse<BranchDto>>> GetBranches([FromQuery] GetBranchesListQuery query, CancellationToken cancellationToken = default)
        => await _mediator.Send(query, cancellationToken);

    /// <summary>
    /// Gets detailed information for a single branch.
    /// </summary>
    /// <param name="id">The branch ID.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The branch details.</returns>
    [HttpGet("{id:guid}")]
    [Authorize(Policy = PolicyNames.Branches.View)]
    public async Task<ApiResponse<BranchDto>> GetBranchById(Guid id, CancellationToken cancellationToken = default)
        => await _mediator.Send(new GetBranchByIdQuery(id), cancellationToken);

    /// <summary>
    /// Creates a new branch office.
    /// </summary>
    /// <param name="command">The create branch command payload.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The newly created branch.</returns>
    [HttpPost]
    [Authorize(Policy = PolicyNames.Branches.Manage)]
    public async Task<ApiResponse<BranchDto>> CreateBranch([FromBody] CreateBranchCommand command, CancellationToken cancellationToken = default)
        => await _mediator.Send(command, cancellationToken);

    /// <summary>
    /// Updates an existing branch office.
    /// </summary>
    /// <param name="id">The branch ID.</param>
    /// <param name="command">The update branch command payload.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The updated branch.</returns>
    [HttpPut("{id:guid}")]
    [Authorize(Policy = PolicyNames.Branches.Manage)]
    public async Task<ApiResponse<BranchDto>> UpdateBranch(Guid id, [FromBody] UpdateBranchCommand command, CancellationToken cancellationToken = default)
        => await _mediator.Send(command with { Id = id }, cancellationToken);

    /// <summary>
    /// Deletes a branch office.
    /// </summary>
    /// <param name="id">The branch ID.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>A confirmation response.</returns>
    [HttpDelete("{id:guid}")]
    [Authorize(Policy = PolicyNames.Branches.Manage)]
    public async Task<ApiResponse<bool>> DeleteBranch(Guid id, CancellationToken cancellationToken = default)
        => await _mediator.Send(new DeleteBranchCommand(id), cancellationToken);

    #endregion
}
