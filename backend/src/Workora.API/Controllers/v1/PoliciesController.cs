using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MediatR;
using Workora.API.Filters;
using Workora.Application.Features.Policies.Commands;
using Workora.Application.Features.Policies.DTOs;
using Workora.Application.Features.Policies.Queries;
using Workora.Shared.Constants.Authorization;
using Workora.Shared.Responses;

namespace Workora.API.Controllers.v1;

/// <summary>
/// Controller for corporate policies, code of conduct handbooks, and employee compliance acknowledgments.
/// </summary>
[ApiController]
[Route("api/v1/policies")]
[RequiresModule(ModuleCodes.Policies)]
public class PoliciesController : ControllerBase
{
    private readonly IMediator _mediator;

    /// <summary>
    /// Initializes a new instance of the <see cref="PoliciesController"/> class.
    /// </summary>
    /// <param name="mediator">The mediator instance.</param>
    public PoliciesController(IMediator mediator)
    {
        _mediator = mediator;
    }

    #region Policies
    /// <summary>
    /// Gets a paginated list of corporate policies for a company.
    /// </summary>
    /// <param name="query">Pagination and company filter.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>A paginated list of policies.</returns>
    [HttpGet]
    [Authorize(Policy = PolicyNames.Policies.View)]
    public async Task<ApiResponse<PagedResponse<PolicyDto>>> GetPolicies([FromQuery] GetPoliciesListQuery query, CancellationToken cancellationToken = default)
        => await _mediator.Send(query, cancellationToken);

    /// <summary>
    /// Gets details of a specific corporate policy.
    /// </summary>
    /// <param name="id">The policy ID.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The policy details.</returns>
    [HttpGet("{id:int}")]
    [Authorize(Policy = PolicyNames.Policies.View)]
    public async Task<ApiResponse<PolicyDto>> GetPolicyById(int id, CancellationToken cancellationToken = default)
        => await _mediator.Send(new GetPolicyByIdQuery(id), cancellationToken);

    /// <summary>
    /// Creates a new corporate policy.
    /// </summary>
    /// <param name="command">The policy creation command payload.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The created policy.</returns>
    [HttpPost]
    [Authorize(Policy = PolicyNames.Policies.Manage)]
    public async Task<ApiResponse<PolicyDto>> CreatePolicy([FromBody] CreatePolicyCommand command, CancellationToken cancellationToken = default)
        => await _mediator.Send(command, cancellationToken);

    /// <summary>
    /// Records the authenticated employee's acknowledgment of a corporate policy.
    /// </summary>
    /// <param name="id">The policy ID.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>A confirmation response.</returns>
    [HttpPost("{id:int}/acknowledge")]
    [Authorize(Policy = PolicyNames.Policies.View)]
    public async Task<ApiResponse<bool>> AcknowledgePolicy(int id, CancellationToken cancellationToken = default)
        => await _mediator.Send(new AcknowledgePolicyCommand(id), cancellationToken);

    /// <summary>
    /// Publishes a new version for an existing policy.
    /// </summary>
    /// <param name="id">The policy ID.</param>
    /// <param name="command">Version creation command payload.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>Updated policy details.</returns>
    [HttpPost("{id:int}/versions")]
    [Authorize(Policy = PolicyNames.Policies.Manage)]
    public async Task<ApiResponse<PolicyDto>> CreatePolicyVersion(int id, [FromBody] CreatePolicyVersionCommand command, CancellationToken cancellationToken = default)
        => await _mediator.Send(command with { PolicyId = id }, cancellationToken);

    /// <summary>
    /// Gets policy compliance acknowledgment audit report.
    /// </summary>
    /// <param name="id">The policy ID.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>Compliance audit statistics.</returns>
    [HttpGet("{id:int}/compliance")]
    [Authorize(Policy = PolicyNames.Policies.Manage)]
    public async Task<ApiResponse<PolicyComplianceAuditDto>> GetComplianceReport(int id, CancellationToken cancellationToken = default)
        => await _mediator.Send(new GetPolicyComplianceReportQuery(id), cancellationToken);

    #endregion
}
