using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Workora.Application.Common.Models;
using Workora.Application.Features.SuperAdmin.Commands.CreateSubscriptionPlan;
using Workora.Application.Features.SuperAdmin.Commands.DeleteSubscriptionPlan;
using Workora.Application.Features.SuperAdmin.Commands.ReactivateOrganization;
using Workora.Application.Features.SuperAdmin.Commands.RegisterOrganization;
using Workora.Application.Features.SuperAdmin.Commands.SuspendOrganization;
using Workora.Application.Features.SuperAdmin.Commands.UpdateOrganization;
using Workora.Application.Features.SuperAdmin.Commands.UpdateSubscriptionPlan;
using Workora.Application.Features.SuperAdmin.DTOs;
using Workora.Application.Features.SuperAdmin.Queries.GetOrganizationById;
using Workora.Application.Features.SuperAdmin.Queries.GetOrganizations;
using Workora.Application.Features.SuperAdmin.Queries.GetSubscriptionPlans;
using Workora.Application.Features.SuperAdmin.Queries.GetSuperAdminMetrics;
using Workora.Shared.Responses;

using Workora.Application.Features.SuperAdmin.Tenants;
using Workora.Application.Features.Tenancy.DTOs;

using Workora.Shared.Constants;

namespace Workora.API.Controllers.v1;

/// <summary>
/// Optional body of an organization status change.
/// </summary>
/// <param name="Reason">The reason.</param>
public sealed record TenantStatusRequest(string? Reason);

/// <summary>
/// Handles SaaS platform administration endpoints for plans, tenant organization lifecycle, and global metrics.
/// </summary>
[ApiController]
[Route("api/v1/superadmin")]
[Authorize(Policy = PolicyNames.Superadmin.Access)]
public class SuperAdminController : ControllerBase
{
    private readonly IMediator _mediator;

    /// <summary>
    /// Initializes a new instance of the <see cref="SuperAdminController"/> class.
    /// </summary>
    /// <param name="mediator">The MediatR instance.</param>
    public SuperAdminController(IMediator mediator)
    {
        _mediator = mediator;
    }

    /// <summary>
    /// Retrieves all subscription plans.
    /// </summary>
    [HttpGet("plans")]
    public async Task<ApiResponse<IReadOnlyList<SubscriptionPlanDto>>> GetPlans(CancellationToken cancellationToken = default)
    {
        return await _mediator.Send(new GetSubscriptionPlansQuery(), cancellationToken);
    }

    /// <summary>
    /// Creates a new subscription plan.
    /// </summary>
    [HttpPost("plans")]
    public async Task<ApiResponse<SubscriptionPlanDto>> CreatePlan([FromBody] CreateSubscriptionPlanCommand command, CancellationToken cancellationToken = default)
    {
        return await _mediator.Send(command, cancellationToken);
    }

    /// <summary>
    /// Updates an existing subscription plan.
    /// </summary>
    /// <param name="id">The subscription plan ID.</param>
    /// <param name="command">The update payload.</param>
    /// <returns>The updated subscription plan.</returns>
    [HttpPut("plans/{id:int}")]
    public async Task<ApiResponse<SubscriptionPlanDto>> UpdatePlan(int id, [FromBody] UpdateSubscriptionPlanCommand command, CancellationToken cancellationToken = default)
    {
        return await _mediator.Send(command with { Id = id }, cancellationToken);
    }

    /// <summary>
    /// Deletes a subscription plan.
    /// </summary>
    /// <param name="id">The subscription plan ID.</param>
    /// <returns>Confirmation of deletion.</returns>
    [HttpDelete("plans/{id:int}")]
    public async Task<ApiResponse<bool>> DeletePlan(int id, CancellationToken cancellationToken = default)
    {
        return await _mediator.Send(new DeleteSubscriptionPlanCommand(id), cancellationToken);
    }

    /// <summary>
    /// Retrieves a paginated list of tenant organizations.
    /// </summary>
    [HttpGet("organizations")]
    public async Task<ApiResponse<PagedResponse<OrganizationDto>>> GetOrganizations([FromQuery] GetOrganizationsQuery query, CancellationToken cancellationToken = default)
    {
        return await _mediator.Send(query, cancellationToken);
    }

    /// <summary>
    /// Registers a new tenant organization.
    /// </summary>
    /// <param name="command">The registration payload.</param>
    /// <returns>The newly registered organization.</returns>
    [HttpPost("organizations")]
    public async Task<ApiResponse<OrganizationDto>> RegisterOrganization([FromBody] RegisterOrganizationCommand command, CancellationToken cancellationToken = default)
    {
        return await _mediator.Send(command, cancellationToken);
    }

    /// <summary>
    /// Retrieves detailed information for a single organization.
    /// </summary>
    /// <param name="id">The organization ID.</param>
    /// <returns>The organization details.</returns>
    [HttpGet("organizations/{id:int}")]
    public async Task<ApiResponse<OrganizationDto>> GetOrganizationById(int id, CancellationToken cancellationToken = default)
    {
        return await _mediator.Send(new GetOrganizationByIdQuery(id), cancellationToken);
    }

    /// <summary>
    /// Updates an existing organization profile.
    /// </summary>
    /// <param name="id">The organization ID.</param>
    /// <param name="command">The update payload.</param>
    /// <returns>The updated organization.</returns>
    [HttpPut("organizations/{id:int}")]
    public async Task<ApiResponse<OrganizationDto>> UpdateOrganization(int id, [FromBody] UpdateOrganizationCommand command, CancellationToken cancellationToken = default)
    {
        return await _mediator.Send(command with { Id = id }, cancellationToken);
    }

    /// <summary>
    /// Suspends a tenant organization.
    /// </summary>
    /// <param name="id">The organization ID.</param>
    /// <returns>Confirmation of suspension.</returns>
    [HttpPatch("organizations/{id:int}/suspend")]
    public async Task<ApiResponse<bool>> SuspendOrganization(int id, CancellationToken cancellationToken = default)
    {
        return await _mediator.Send(new SuspendOrganizationCommand(id), cancellationToken);
    }

    /// <summary>
    /// Reactivates a suspended tenant organization.
    /// </summary>
    /// <param name="id">The organization ID.</param>
    /// <returns>Confirmation of reactivation.</returns>
    [HttpPatch("organizations/{id:int}/reactivate")]
    public async Task<ApiResponse<bool>> ReactivateOrganization(int id, CancellationToken cancellationToken = default)
    {
        return await _mediator.Send(new ReactivateOrganizationCommand(id), cancellationToken);
    }

    /// <summary>Gets an organization's profile, subscription, usage and modules by tenant uuid.</summary>
    [HttpGet("organizations/{uuid:guid}")]
    public async Task<ApiResponse<TenantProfileDto>> GetOrganizationDetails(Guid uuid, CancellationToken cancellationToken = default)
        => await _mediator.Send(new GetTenantDetailsQuery(uuid), cancellationToken);

    /// <summary>Gets an organization's subscription.</summary>
    [HttpGet("organizations/{uuid:guid}/subscription")]
    public async Task<ApiResponse<TenantProfileDto>> GetOrganizationSubscription(Guid uuid, CancellationToken cancellationToken = default)
        => await _mediator.Send(new GetTenantDetailsQuery(uuid), cancellationToken);

    /// <summary>Changes an organization's plan, period and limits.</summary>
    [HttpPut("organizations/{uuid:guid}/subscription")]
    public async Task<ApiResponse<TenantProfileDto>> ChangeOrganizationSubscription(Guid uuid, [FromBody] ChangeTenantSubscriptionCommand command, CancellationToken cancellationToken = default)
        => await _mediator.Send(command with { TenantUuid = uuid }, cancellationToken);

    /// <summary>Gets an organization's effective modules and overrides.</summary>
    [HttpGet("organizations/{uuid:guid}/modules")]
    public async Task<ApiResponse<TenantProfileDto>> GetOrganizationModules(Guid uuid, CancellationToken cancellationToken = default)
        => await _mediator.Send(new GetTenantDetailsQuery(uuid), cancellationToken);

    /// <summary>Replaces an organization's module overrides.</summary>
    [HttpPut("organizations/{uuid:guid}/modules")]
    public async Task<ApiResponse<TenantProfileDto>> SetOrganizationModules(Guid uuid, [FromBody] List<ModuleOverrideDto> overrides, CancellationToken cancellationToken = default)
        => await _mediator.Send(new SetTenantModuleOverridesCommand(uuid, overrides), cancellationToken);

    /// <summary>Suspends an organization.</summary>
    [HttpPatch("organizations/{uuid:guid}/suspend")]
    public async Task<ApiResponse<TenantProfileDto>> SuspendOrganizationByUuid(Guid uuid, [FromBody] TenantStatusRequest? request = null, CancellationToken cancellationToken = default)
        => await _mediator.Send(new ChangeTenantStatusCommand(uuid, TenantStatusAction.Suspend, request?.Reason), cancellationToken);

    /// <summary>Reactivates an organization.</summary>
    [HttpPatch("organizations/{uuid:guid}/reactivate")]
    public async Task<ApiResponse<TenantProfileDto>> ReactivateOrganizationByUuid(Guid uuid, CancellationToken cancellationToken = default)
        => await _mediator.Send(new ChangeTenantStatusCommand(uuid, TenantStatusAction.Reactivate), cancellationToken);

    /// <summary>Cancels an organization: nobody can sign in and every session ends.</summary>
    [HttpPatch("organizations/{uuid:guid}/cancel")]
    public async Task<ApiResponse<TenantProfileDto>> CancelOrganization(Guid uuid, [FromBody] TenantStatusRequest? request = null, CancellationToken cancellationToken = default)
        => await _mediator.Send(new ChangeTenantStatusCommand(uuid, TenantStatusAction.Cancel, request?.Reason), cancellationToken);

    /// <summary>Downloads every record of an organization as a ZIP of CSV files.</summary>
    [HttpGet("organizations/{uuid:guid}/export")]
    [ProducesResponseType(typeof(FileResult), StatusCodes.Status200OK, "application/zip")]
    public async Task<IActionResult> ExportOrganization(Guid uuid, CancellationToken cancellationToken = default)
        => Workora.API.Extensions.TenantExportResult.From(await _mediator.Send(new Workora.Application.Features.Tenancy.ExportTenantDataQuery(uuid), cancellationToken));

    /// <summary>Permanently deletes a cancelled organization's data now. <paramref name="request"/> must repeat the organization code.</summary>
    [HttpPost("organizations/{uuid:guid}/purge")]
    public async Task<ApiResponse<IReadOnlyDictionary<string, int>>> PurgeOrganization(Guid uuid, [FromBody] TenantPurgeRequest request, CancellationToken cancellationToken = default)
        => await _mediator.Send(new Workora.Application.Features.Tenancy.PurgeTenantDataCommand(uuid, request.ConfirmCode), cancellationToken);

    /// <summary>Runs the subscription lifecycle rules now (normally hourly).</summary>
    [HttpPost("lifecycle/run")]
    public async Task<ApiResponse<Workora.Application.Common.Interfaces.TenantLifecycleResult>> RunLifecycle([FromQuery] DateOnly? today = null, CancellationToken cancellationToken = default)
        => await _mediator.Send(new RunTenantLifecycleCommand(today), cancellationToken);

    /// <summary>
    /// Retrieves platform global metrics.
    /// </summary>
    [HttpGet("metrics")]
    public async Task<ApiResponse<SuperAdminMetricsDto>> GetMetrics(CancellationToken cancellationToken = default)
    {
        return await _mediator.Send(new GetSuperAdminMetricsQuery(), cancellationToken);
    }
}

/// <summary>Body of the purge request.</summary>
/// <param name="ConfirmCode">The organization code, typed again to confirm.</param>
public sealed record TenantPurgeRequest(string ConfirmCode);
