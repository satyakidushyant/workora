using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MediatR;
using Workora.API.Extensions;
using Workora.API.Filters;
using Workora.API.Models;
using Workora.Application.Features.Policies.Commands;
using Workora.Application.Features.Policies.DTOs;
using Workora.Application.Features.Policies.Queries;
using Workora.Domain.Enums;
using Workora.Shared.Constants.Authorization;
using Workora.Shared.Constants.Domain;
using Workora.Shared.Constants.Infrastructure;
using Workora.Shared.Responses;

namespace Workora.API.Controllers.v1;

/// <summary>
/// Policies: versioned company policies, their publication and employees' acknowledgments (FR-35).
/// </summary>
[ApiController]
[Route("api/v1/policies")]
[RequiresModule(ModuleCodes.Policies)]
public class PoliciesController : ControllerBase
{
    private const long MaxRequestBytes = PolicyLimits.MaxFileBytes + (1024 * 1024);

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
    /// Lists the active company's policies: every one for HR, the published ones for everyone else, with the caller's acknowledgments.
    /// </summary>
    /// <param name="query">Status, category, waiting for my acknowledgment, search and paging.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>An API response with a page of policies.</returns>
    [HttpGet]
    [Authorize(Policy = PolicyNames.Policies.View)]
    public async Task<ApiResponse<PolicyPageDto>> GetPolicies([FromQuery] GetPoliciesQuery query, CancellationToken cancellationToken = default)
        => await _mediator.Send(query, cancellationToken);

    /// <summary>
    /// Creates a draft policy with its first version.
    /// </summary>
    /// <param name="command">The details and the text.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>An API response with the policy.</returns>
    [HttpPost]
    [Authorize(Policy = PolicyNames.Policies.Manage)]
    public async Task<ApiResponse<PolicyDetailDto>> Create([FromBody] CreatePolicyCommand command, CancellationToken cancellationToken = default)
        => await _mediator.Send(command, cancellationToken);

    /// <summary>
    /// Gets a policy: the version in force, its history, the draft for HR and the caller's acknowledgment.
    /// </summary>
    /// <param name="id">The policy ID.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>An API response with the policy.</returns>
    [HttpGet("{id:guid}")]
    [Authorize(Policy = PolicyNames.Policies.View)]
    public async Task<ApiResponse<PolicyDetailDto>> GetPolicy(Guid id, CancellationToken cancellationToken = default)
        => await _mediator.Send(new GetPolicyQuery(id), cancellationToken);

    /// <summary>
    /// Changes a policy's title, category, summary and whether employees acknowledge it.
    /// </summary>
    /// <param name="id">The policy ID.</param>
    /// <param name="body">The details.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>An API response with the policy.</returns>
    [HttpPut("{id:guid}")]
    [Authorize(Policy = PolicyNames.Policies.Manage)]
    public async Task<ApiResponse<PolicyDetailDto>> Update(Guid id, [FromBody] PolicyDetailsRequest body, CancellationToken cancellationToken = default)
        => await _mediator.Send(new UpdatePolicyCommand(id, body.Title, body.Category, body.Summary, body.RequiresAcknowledgment), cancellationToken);

    /// <summary>
    /// Deletes a policy that was never published.
    /// </summary>
    /// <param name="id">The policy ID.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>An API response.</returns>
    [HttpDelete("{id:guid}")]
    [Authorize(Policy = PolicyNames.Policies.Manage)]
    public async Task<ApiResponse<bool>> Delete(Guid id, CancellationToken cancellationToken = default)
        => await _mediator.Send(new DeletePolicyCommand(id), cancellationToken);

    /// <summary>
    /// Publishes the draft version: it becomes the version in force and employees are asked to acknowledge it.
    /// </summary>
    /// <param name="id">The policy ID.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>An API response with the policy.</returns>
    [HttpPost("{id:guid}/publish")]
    [Authorize(Policy = PolicyNames.Policies.Manage)]
    public async Task<ApiResponse<PolicyDetailDto>> Publish(Guid id, CancellationToken cancellationToken = default)
        => await _mediator.Send(new MovePolicyCommand(id, PolicyMove.Publish), cancellationToken);

    /// <summary>
    /// Takes a published policy out of force.
    /// </summary>
    /// <param name="id">The policy ID.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>An API response with the policy.</returns>
    [HttpPost("{id:guid}/archive")]
    [Authorize(Policy = PolicyNames.Policies.Manage)]
    public async Task<ApiResponse<PolicyDetailDto>> Archive(Guid id, CancellationToken cancellationToken = default)
        => await _mediator.Send(new MovePolicyCommand(id, PolicyMove.Archive), cancellationToken);

    /// <summary>
    /// Puts an archived policy back in force.
    /// </summary>
    /// <param name="id">The policy ID.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>An API response with the policy.</returns>
    [HttpPost("{id:guid}/restore")]
    [Authorize(Policy = PolicyNames.Policies.Manage)]
    public async Task<ApiResponse<PolicyDetailDto>> Restore(Guid id, CancellationToken cancellationToken = default)
        => await _mediator.Send(new MovePolicyCommand(id, PolicyMove.Restore), cancellationToken);

    /// <summary>
    /// The signed-in employee acknowledges the version in force (the one they read).
    /// </summary>
    /// <param name="id">The policy ID.</param>
    /// <param name="body">The version number they read.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>An API response with the policy.</returns>
    [HttpPost("{id:guid}/acknowledge")]
    [Authorize(Policy = PolicyNames.Policies.View)]
    public async Task<ApiResponse<PolicyDetailDto>> Acknowledge(Guid id, [FromBody] AcknowledgePolicyRequest body, CancellationToken cancellationToken = default)
        => await _mediator.Send(new AcknowledgePolicyCommand(id, body.VersionNumber), cancellationToken);

    /// <summary>
    /// Who acknowledged the version in force and who has not (FR-35.3).
    /// </summary>
    /// <param name="id">The policy ID.</param>
    /// <param name="query">Acknowledged or pending, department, search and paging.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>An API response with a page of employees.</returns>
    [HttpGet("{id:guid}/acknowledgments")]
    [Authorize(Policy = PolicyNames.Policies.Manage)]
    public async Task<ApiResponse<PolicyAcknowledgmentPageDto>> GetAcknowledgments(Guid id, [FromQuery] GetPolicyAcknowledgmentsQuery query,
        CancellationToken cancellationToken = default)
        => await _mediator.Send(query with { Id = id }, cancellationToken);
    #endregion

    #region Versions
    /// <summary>
    /// Starts the next version of a published policy as a draft, copied from the version in force.
    /// </summary>
    /// <param name="id">The policy ID.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>An API response with the policy.</returns>
    [HttpPost("{id:guid}/versions")]
    [Authorize(Policy = PolicyNames.Policies.Manage)]
    public async Task<ApiResponse<PolicyDetailDto>> StartVersion(Guid id, CancellationToken cancellationToken = default)
        => await _mediator.Send(new StartPolicyVersionCommand(id), cancellationToken);

    /// <summary>
    /// Changes the draft version's text, what changed and when it takes effect.
    /// </summary>
    /// <param name="id">The policy ID.</param>
    /// <param name="body">The draft.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>An API response with the policy.</returns>
    [HttpPut("{id:guid}/draft")]
    [Authorize(Policy = PolicyNames.Policies.Manage)]
    public async Task<ApiResponse<PolicyDetailDto>> SaveDraft(Guid id, [FromBody] PolicyDraftRequest body, CancellationToken cancellationToken = default)
        => await _mediator.Send(new SavePolicyDraftCommand(id, body.Content, body.ChangeNote, body.EffectiveDate), cancellationToken);

    /// <summary>
    /// Throws away the draft of a new version.
    /// </summary>
    /// <param name="id">The policy ID.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>An API response with the policy.</returns>
    [HttpDelete("{id:guid}/draft")]
    [Authorize(Policy = PolicyNames.Policies.Manage)]
    public async Task<ApiResponse<PolicyDetailDto>> DiscardDraft(Guid id, CancellationToken cancellationToken = default)
        => await _mediator.Send(new MovePolicyCommand(id, PolicyMove.DiscardDraft), cancellationToken);

    /// <summary>
    /// Attaches a file (PDF or Word) to the draft version in place of any earlier one.
    /// </summary>
    /// <param name="id">The policy ID.</param>
    /// <param name="form">The file.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>An API response with the policy.</returns>
    [HttpPost("{id:guid}/draft/file")]
    [Authorize(Policy = PolicyNames.Policies.Manage)]
    [Consumes("multipart/form-data")]
    [RequestSizeLimit(MaxRequestBytes)]
    [RequestFormLimits(MultipartBodyLengthLimit = MaxRequestBytes)]
    public async Task<ApiResponse<PolicyDetailDto>> AttachFile(Guid id, [FromForm] PolicyFileForm form, CancellationToken cancellationToken = default)
        => await _mediator.Send(new SetPolicyDraftFileCommand(id, form.File.ToUploadedFile()), cancellationToken);

    /// <summary>
    /// Removes the draft version's file.
    /// </summary>
    /// <param name="id">The policy ID.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>An API response with the policy.</returns>
    [HttpDelete("{id:guid}/draft/file")]
    [Authorize(Policy = PolicyNames.Policies.Manage)]
    public async Task<ApiResponse<PolicyDetailDto>> RemoveFile(Guid id, CancellationToken cancellationToken = default)
        => await _mediator.Send(new SetPolicyDraftFileCommand(id, null, Remove: true), cancellationToken);

    /// <summary>
    /// Gets one version of a policy with its text: published versions, and the draft for HR.
    /// </summary>
    /// <param name="id">The policy ID.</param>
    /// <param name="versionId">The version ID.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>An API response with the version.</returns>
    [HttpGet("{id:guid}/versions/{versionId:guid}")]
    [Authorize(Policy = PolicyNames.Policies.View)]
    public async Task<ApiResponse<PolicyVersionDto>> GetVersion(Guid id, Guid versionId, CancellationToken cancellationToken = default)
        => await _mediator.Send(new GetPolicyVersionQuery(id, versionId), cancellationToken);

    /// <summary>
    /// Downloads a version's attached file through the API.
    /// </summary>
    /// <param name="versionId">The version ID.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The file.</returns>
    [HttpGet("versions/{versionId:guid}/file")]
    [Authorize(Policy = PolicyNames.Policies.View)]
    [ProducesResponseType(typeof(FileResult), StatusCodes.Status200OK, ContentTypes.Pdf)]
    public async Task<IActionResult> DownloadFile(Guid versionId, CancellationToken cancellationToken = default)
        => this.ToFileResult(await _mediator.Send(new GetPolicyFileQuery(versionId), cancellationToken));
    #endregion
}
