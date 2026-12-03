using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MediatR;
using Workora.API.Filters;
using Workora.Application.Features.Onboarding.Commands;
using Workora.Application.Features.Onboarding.DTOs;
using Workora.Application.Features.Onboarding.Queries;
using Workora.Shared.Constants.Authorization;
using Workora.Shared.Responses;

namespace Workora.API.Controllers.v1;

/// <summary>
/// Controller for managing onboarding checklists and employee onboarding status.
/// </summary>
[ApiController]
[Route("api/v1/onboarding")]
[RequiresModule(ModuleCodes.Onboarding)]
public class OnboardingController : ControllerBase
{
    private readonly IMediator _mediator;

    /// <summary>
    /// Initializes a new instance of the <see cref="OnboardingController"/> class.
    /// </summary>
    /// <param name="mediator">The mediator instance.</param>
    public OnboardingController(IMediator mediator)
    {
        _mediator = mediator;
    }

    #region Checklists
    /// <summary>
    /// Lists all onboarding checklists for the company.
    /// </summary>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>A list of onboarding checklists.</returns>
    [HttpGet("checklists")]
    [Authorize(Policy = PolicyNames.Onboarding.View)]
    public async Task<ApiResponse<IReadOnlyList<OnboardingChecklistDto>>> GetChecklists(CancellationToken cancellationToken = default)
        => await _mediator.Send(new GetOnboardingChecklistsQuery(), cancellationToken);

    /// <summary>
    /// Creates a new onboarding checklist item.
    /// </summary>
    /// <param name="command">The checklist details.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The created checklist item.</returns>
    [HttpPost("checklists")]
    [Authorize(Policy = PolicyNames.Onboarding.Manage)]
    public async Task<ApiResponse<OnboardingChecklistDto>> CreateChecklist([FromBody] CreateOnboardingChecklistCommand command, CancellationToken cancellationToken = default)
        => await _mediator.Send(command, cancellationToken);

    #endregion

    #region Employee onboarding
    /// <summary>
    /// Gets the onboarding status for a specific employee.
    /// </summary>
    /// <param name="id">The employee ID.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The employee's onboarding state.</returns>
    [HttpGet("employee/{id:int}")]
    [Authorize(Policy = PolicyNames.Onboarding.View)]
    public async Task<ApiResponse<EmployeeOnboardingStateDto>> GetEmployeeOnboardingState(int id, CancellationToken cancellationToken = default)
        => await _mediator.Send(new GetEmployeeOnboardingStateQuery(id), cancellationToken);

    /// <summary>
    /// Verifies an onboarding item for an employee.
    /// </summary>
    /// <param name="command">The verify payload.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>A confirmation response.</returns>
    [HttpPatch("verify-item")]
    [Authorize(Policy = PolicyNames.Onboarding.Manage)]
    public async Task<ApiResponse<bool>> VerifyItem([FromBody] VerifyOnboardingItemCommand command, CancellationToken cancellationToken = default)
        => await _mediator.Send(command, cancellationToken);

    #endregion
}
