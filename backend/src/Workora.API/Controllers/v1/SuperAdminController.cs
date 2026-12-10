using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MediatR;
using Workora.API.Extensions;
using Workora.API.Models;
using Workora.Application.Common.Interfaces;
using Workora.Application.Common.Models;
using Workora.Application.Features.Broadcasts.Commands;
using Workora.Application.Features.Broadcasts.DTOs;
using Workora.Application.Features.Broadcasts.Queries;
using Workora.Application.Features.SuperAdmin.Commands;
using Workora.Application.Features.SuperAdmin.DTOs;
using Workora.Application.Features.SuperAdmin.Queries;
using Workora.Application.Features.SystemSettings.Commands;
using Workora.Application.Features.SystemSettings.DTOs;
using Workora.Application.Features.SystemSettings.Queries;
using Workora.Application.Features.Tenancy.Commands;
using Workora.Application.Features.Tenancy.DTOs;
using Workora.Application.Features.Tenancy.Queries;
using Workora.Domain.Enums;
using Workora.Shared.Constants.Authorization;
using Workora.Shared.Constants.Infrastructure;
using Workora.Shared.Responses;

namespace Workora.API.Controllers.v1;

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
    /// <param name="mediator">The mediator instance.</param>
    public SuperAdminController(IMediator mediator)
    {
        _mediator = mediator;
    }

    #region Plans
    /// <summary>
    /// Retrieves all subscription plans.
    /// </summary>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>An API response with the plans.</returns>
    [HttpGet("plans")]
    public async Task<ApiResponse<IReadOnlyList<SubscriptionPlanDto>>> GetPlans(CancellationToken cancellationToken = default)
    {
        return await _mediator.Send(new GetSubscriptionPlansQuery(), cancellationToken);
    }

    /// <summary>
    /// Creates a new subscription plan.
    /// </summary>
    /// <param name="command">The plan details.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>An API response with the plan.</returns>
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
    /// <param name="cancellationToken">Cancels the request.</param>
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
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>Confirmation of deletion.</returns>
    [HttpDelete("plans/{id:int}")]
    public async Task<ApiResponse<bool>> DeletePlan(int id, CancellationToken cancellationToken = default)
    {
        return await _mediator.Send(new DeleteSubscriptionPlanCommand(id), cancellationToken);
    }

    #endregion

    #region Organizations
    /// <summary>
    /// Retrieves a paginated list of tenant organizations.
    /// </summary>
    /// <param name="query">The filters and page.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>An API response with a page of organizations.</returns>
    [HttpGet("organizations")]
    public async Task<ApiResponse<PagedResponse<OrganizationDto>>> GetOrganizations([FromQuery] GetOrganizationsQuery query, CancellationToken cancellationToken = default)
    {
        return await _mediator.Send(query, cancellationToken);
    }

    /// <summary>
    /// Registers a new tenant organization.
    /// </summary>
    /// <param name="command">The registration payload.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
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
    /// <param name="cancellationToken">Cancels the request.</param>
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
    /// <param name="cancellationToken">Cancels the request.</param>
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
    /// <param name="cancellationToken">Cancels the request.</param>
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
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>Confirmation of reactivation.</returns>
    [HttpPatch("organizations/{id:int}/reactivate")]
    public async Task<ApiResponse<bool>> ReactivateOrganization(int id, CancellationToken cancellationToken = default)
    {
        return await _mediator.Send(new ReactivateOrganizationCommand(id), cancellationToken);
    }

    /// <summary>
    /// Gets an organization's profile, subscription, usage and modules by tenant uuid.
    /// </summary>
    /// <param name="uuid">The organization's UUID.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>An API response with the organization.</returns>
    [HttpGet("organizations/{uuid:guid}")]
    public async Task<ApiResponse<TenantProfileDto>> GetOrganizationDetails(Guid uuid, CancellationToken cancellationToken = default)
        => await _mediator.Send(new GetTenantDetailsQuery(uuid), cancellationToken);

    /// <summary>
    /// Changes an organization's profile: name, legal name, email, phone, country and time zone (FR-02.4).
    /// </summary>
    /// <param name="uuid">The organization's UUID.</param>
    /// <param name="command">The new profile.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>An API response with the organization.</returns>
    [HttpPut("organizations/{uuid:guid}")]
    public async Task<ApiResponse<TenantProfileDto>> UpdateOrganizationProfile(Guid uuid, [FromBody] UpdateOrganizationProfileCommand command, CancellationToken cancellationToken = default)
        => await _mediator.Send(command with { TenantUuid = uuid }, cancellationToken);

    /// <summary>
    /// Gets an organization's subscription.
    /// </summary>
    /// <param name="uuid">The organization's UUID.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>An API response with the organization.</returns>
    [HttpGet("organizations/{uuid:guid}/subscription")]
    public async Task<ApiResponse<TenantProfileDto>> GetOrganizationSubscription(Guid uuid, CancellationToken cancellationToken = default)
        => await _mediator.Send(new GetTenantDetailsQuery(uuid), cancellationToken);

    /// <summary>
    /// Changes an organization's plan, period and limits.
    /// </summary>
    /// <param name="uuid">The organization's UUID.</param>
    /// <param name="command">The plan details.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>An API response with the organization.</returns>
    [HttpPut("organizations/{uuid:guid}/subscription")]
    public async Task<ApiResponse<TenantProfileDto>> ChangeOrganizationSubscription(Guid uuid, [FromBody] ChangeTenantSubscriptionCommand command, CancellationToken cancellationToken = default)
        => await _mediator.Send(command with { TenantUuid = uuid }, cancellationToken);

    /// <summary>
    /// Gets an organization's effective modules and overrides.
    /// </summary>
    /// <param name="uuid">The organization's UUID.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>An API response with the organization.</returns>
    [HttpGet("organizations/{uuid:guid}/modules")]
    public async Task<ApiResponse<TenantProfileDto>> GetOrganizationModules(Guid uuid, CancellationToken cancellationToken = default)
        => await _mediator.Send(new GetTenantDetailsQuery(uuid), cancellationToken);

    /// <summary>
    /// Replaces an organization's module overrides.
    /// </summary>
    /// <param name="uuid">The organization's UUID.</param>
    /// <param name="overrides">The modules to switch on or off for this organization.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>An API response with the organization.</returns>
    [HttpPut("organizations/{uuid:guid}/modules")]
    public async Task<ApiResponse<TenantProfileDto>> SetOrganizationModules(Guid uuid, [FromBody] List<ModuleOverrideDto> overrides, CancellationToken cancellationToken = default)
        => await _mediator.Send(new SetTenantModuleOverridesCommand(uuid, overrides), cancellationToken);

    /// <summary>
    /// Suspends an organization.
    /// </summary>
    /// <param name="uuid">The organization's UUID.</param>
    /// <param name="request">The reason, at least 5 characters (FR-02.4).</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>An API response with the organization.</returns>
    [HttpPatch("organizations/{uuid:guid}/suspend")]
    public async Task<ApiResponse<TenantProfileDto>> SuspendOrganizationByUuid(Guid uuid, [FromBody] TenantStatusRequest? request = null, CancellationToken cancellationToken = default)
        => await _mediator.Send(new ChangeTenantStatusCommand(uuid, TenantStatusAction.Suspend, request?.Reason), cancellationToken);

    /// <summary>
    /// Reactivates an organization.
    /// </summary>
    /// <param name="uuid">The organization's UUID.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>An API response with the organization.</returns>
    [HttpPatch("organizations/{uuid:guid}/reactivate")]
    public async Task<ApiResponse<TenantProfileDto>> ReactivateOrganizationByUuid(Guid uuid, CancellationToken cancellationToken = default)
        => await _mediator.Send(new ChangeTenantStatusCommand(uuid, TenantStatusAction.Reactivate), cancellationToken);

    /// <summary>
    /// Cancels an organization: nobody can sign in and every session ends.
    /// </summary>
    /// <param name="uuid">The organization's UUID.</param>
    /// <param name="request">The reason, at least 5 characters (FR-02.4).</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>An API response with the organization.</returns>
    [HttpPatch("organizations/{uuid:guid}/cancel")]
    public async Task<ApiResponse<TenantProfileDto>> CancelOrganization(Guid uuid, [FromBody] TenantStatusRequest? request = null, CancellationToken cancellationToken = default)
        => await _mediator.Send(new ChangeTenantStatusCommand(uuid, TenantStatusAction.Cancel, request?.Reason), cancellationToken);

    /// <summary>
    /// Downloads every record of an organization as a ZIP of CSV files.
    /// </summary>
    /// <param name="uuid">The organization's UUID.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The file.</returns>
    [HttpGet("organizations/{uuid:guid}/export")]
    [ProducesResponseType(typeof(FileResult), StatusCodes.Status200OK, ContentTypes.Zip)]
    public async Task<IActionResult> ExportOrganization(Guid uuid, CancellationToken cancellationToken = default)
        => TenantExportResult.From(await _mediator.Send(new ExportTenantDataQuery(uuid), cancellationToken));

    /// <summary>
    /// Permanently deletes a cancelled organization's data now. <paramref name="request"/> must repeat the organization code.
    /// </summary>
    /// <param name="uuid">The organization's UUID.</param>
    /// <param name="request">The organization's code, typed again to confirm.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>An API response with the number of rows removed per table.</returns>
    [HttpPost("organizations/{uuid:guid}/purge")]
    public async Task<ApiResponse<IReadOnlyDictionary<string, int>>> PurgeOrganization(Guid uuid, [FromBody] TenantPurgeRequest request, CancellationToken cancellationToken = default)
        => await _mediator.Send(new PurgeTenantDataCommand(uuid, request.ConfirmCode), cancellationToken);

    /// <summary>
    /// Runs the subscription lifecycle rules now (normally hourly).
    /// </summary>
    /// <param name="today">The day to run it for (defaults to today).</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>An API response with what the run changed.</returns>
    [HttpPost("lifecycle/run")]
    public async Task<ApiResponse<TenantLifecycleResult>> RunLifecycle([FromQuery] DateOnly? today = null, CancellationToken cancellationToken = default)
        => await _mediator.Send(new RunTenantLifecycleCommand(today), cancellationToken);

    #endregion

    #region Platform settings
    /// <summary>
    /// Gets the platform defaults of the company settings by group, each with its value, built-in default and bounds.
    /// </summary>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The platform defaults.</returns>
    [HttpGet("settings")]
    public async Task<ApiResponse<CompanySettingsDto>> GetPlatformSettings(CancellationToken cancellationToken = default)
        => await _mediator.Send(new GetPlatformSettingsQuery(), cancellationToken);

    /// <summary>
    /// Changes some platform defaults; a null value goes back to the built-in default. All are saved or none. Companies that have not
    /// chosen their own value use the new defaults at once.
    /// </summary>
    /// <param name="command">The new values.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The platform defaults after saving.</returns>
    [HttpPut("settings")]
    public async Task<ApiResponse<CompanySettingsDto>> UpdatePlatformSettings([FromBody] UpdatePlatformSettingsCommand command, CancellationToken cancellationToken = default)
        => await _mediator.Send(command, cancellationToken);

    #endregion

    #region Broadcasts
    /// <summary>
    /// Lists the notices sent to TenantAdmins (FR-37.5), newest first: what, to which organizations, how many admins and emails, by whom.
    /// </summary>
    /// <param name="pageNumber">The page, from 1.</param>
    /// <param name="pageSize">Broadcasts per page, at most 50.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>A page of broadcasts.</returns>
    [HttpGet("broadcasts")]
    public async Task<ApiResponse<PagedResult<BroadcastDto>>> GetBroadcasts([FromQuery] int pageNumber = 1, [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default)
        => await _mediator.Send(new GetBroadcastsQuery(pageNumber, pageSize), cancellationToken);

    /// <summary>
    /// Counts whom a broadcast to all or to the chosen organizations would reach, before it is sent.
    /// </summary>
    /// <param name="query">All organizations, or the chosen ones.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>Organizations, admins and admins with an email.</returns>
    [HttpPost("broadcasts/audience")]
    public async Task<ApiResponse<BroadcastAudienceDto>> GetBroadcastAudience([FromBody] GetBroadcastAudienceQuery query,
        CancellationToken cancellationToken = default)
        => await _mediator.Send(query, cancellationToken);

    /// <summary>
    /// Sends a notice to the TenantAdmins of every organization or the chosen ones: an in-app notification each and, if asked, an email
    /// from Workora. Not in support mode.
    /// </summary>
    /// <param name="command">The notice and its organizations.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The sent broadcast.</returns>
    [HttpPost("broadcasts")]
    public async Task<ApiResponse<BroadcastDto>> SendBroadcast([FromBody] SendBroadcastCommand command, CancellationToken cancellationToken = default)
        => await _mediator.Send(command, cancellationToken);

    #endregion

    #region Metrics
    /// <summary>
    /// Retrieves platform global metrics.
    /// </summary>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>An API response with the platform metrics.</returns>
    [HttpGet("metrics")]
    public async Task<ApiResponse<SuperAdminMetricsDto>> GetMetrics(CancellationToken cancellationToken = default)
    {
        return await _mediator.Send(new GetSuperAdminMetricsQuery(), cancellationToken);
    }

    #endregion
}
