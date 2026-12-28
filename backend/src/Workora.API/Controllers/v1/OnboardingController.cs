using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MediatR;
using Workora.API.Extensions;
using Workora.API.Filters;
using Workora.API.Models;
using Workora.Application.Features.Onboarding.Commands;
using Workora.Application.Features.Onboarding.DTOs;
using Workora.Application.Features.Onboarding.Queries;
using Workora.Domain.Enums;
using Workora.Shared.Constants.Authorization;
using Workora.Shared.Constants.Domain;
using Workora.Shared.Constants.Infrastructure;
using Workora.Shared.Responses;

namespace Workora.API.Controllers.v1;

/// <summary>
/// Onboarding: the company checklist, each new joiner's onboarding, and the documents they hand in.
/// </summary>
[ApiController]
[Route("api/v1/onboarding")]
[RequiresModule(ModuleCodes.Onboarding)]
public class OnboardingController : ControllerBase
{
    private const long MaxRequestBytes = OnboardingLimits.MaxDocumentBytes + (1024 * 1024);

    private readonly IMediator _mediator;

    /// <summary>
    /// Initializes a new instance of the <see cref="OnboardingController"/> class.
    /// </summary>
    /// <param name="mediator">The mediator instance.</param>
    public OnboardingController(IMediator mediator)
    {
        _mediator = mediator;
    }

    #region Checklist
    /// <summary>
    /// Lists the active company's onboarding checklist.
    /// </summary>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>An API response with the checklist items.</returns>
    [HttpGet("checklist")]
    [Authorize(Policy = PolicyNames.Onboarding.View)]
    public async Task<ApiResponse<IReadOnlyList<ChecklistItemDto>>> GetChecklist(CancellationToken cancellationToken = default)
        => await _mediator.Send(new GetChecklistQuery(), cancellationToken);

    /// <summary>
    /// Adds an item to the checklist.
    /// </summary>
    /// <param name="body">The details.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>An API response with the checklist item.</returns>
    [HttpPost("checklist")]
    [Authorize(Policy = PolicyNames.Onboarding.Manage)]
    public async Task<ApiResponse<ChecklistItemDto>> AddChecklistItem([FromBody] ChecklistItemRequest body, CancellationToken cancellationToken = default)
        => await _mediator.Send(new CreateChecklistItemCommand(body.Title, body.Description, body.Owner, body.IsMandatory, body.DueDays, body.DocumentType), cancellationToken);

    /// <summary>
    /// Changes a checklist item; onboardings already started keep their copy.
    /// </summary>
    /// <param name="id">The onboarding ID.</param>
    /// <param name="body">The details.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>An API response with the checklist item.</returns>
    [HttpPut("checklist/{id:guid}")]
    [Authorize(Policy = PolicyNames.Onboarding.Manage)]
    public async Task<ApiResponse<ChecklistItemDto>> UpdateChecklistItem(Guid id, [FromBody] ChecklistItemRequest body, CancellationToken cancellationToken = default)
        => await _mediator.Send(new UpdateChecklistItemCommand(id, body.Title, body.Description, body.Owner, body.IsMandatory, body.DueDays, body.DocumentType), cancellationToken);

    /// <summary>
    /// Takes an item out of the checklist.
    /// </summary>
    /// <param name="id">The onboarding ID.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>An API response with true when removed.</returns>
    [HttpDelete("checklist/{id:guid}")]
    [Authorize(Policy = PolicyNames.Onboarding.Manage)]
    public async Task<ApiResponse<bool>> RemoveChecklistItem(Guid id, CancellationToken cancellationToken = default)
        => await _mediator.Send(new RemoveChecklistItemCommand(id), cancellationToken);

    /// <summary>
    /// Adds the suggested items the checklist does not have yet.
    /// </summary>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>An API response with the checklist items.</returns>
    [HttpPost("checklist/suggested")]
    [Authorize(Policy = PolicyNames.Onboarding.Manage)]
    public async Task<ApiResponse<IReadOnlyList<ChecklistItemDto>>> AddSuggestedChecklist(CancellationToken cancellationToken = default)
        => await _mediator.Send(new AddSuggestedChecklistCommand(), cancellationToken);

    #endregion

    #region Onboardings
    /// <summary>
    /// Lists the company's onboardings with their progress and the headline numbers.
    /// </summary>
    /// <param name="query">The filters and page.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>An API response with a page of onboardings and the counts.</returns>
    [HttpGet]
    [Authorize(Policy = PolicyNames.Onboarding.View)]
    public async Task<ApiResponse<OnboardingPageDto>> GetOnboardings([FromQuery] GetOnboardingsQuery query, CancellationToken cancellationToken = default)
        => await _mediator.Send(query, cancellationToken);

    /// <summary>
    /// Starts an employee's onboarding from the checklist.
    /// </summary>
    /// <param name="body">The details.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>An API response with the onboarding and its items.</returns>
    [HttpPost]
    [Authorize(Policy = PolicyNames.Onboarding.Manage)]
    public async Task<ApiResponse<OnboardingDetailDto>> StartOnboarding([FromBody] StartOnboardingRequest body, CancellationToken cancellationToken = default)
        => await _mediator.Send(new StartOnboardingCommand(body.EmployeeId, body.StartDate), cancellationToken);

    /// <summary>
    /// Gets an onboarding with its items. Open to HR, the employee and their manager.
    /// </summary>
    /// <param name="id">The onboarding ID.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>An API response with the onboarding and its items.</returns>
    [HttpGet("{id:guid}")]
    [Authorize]
    public async Task<ApiResponse<OnboardingDetailDto>> GetOnboarding(Guid id, CancellationToken cancellationToken = default)
        => await _mediator.Send(new GetOnboardingQuery(id), cancellationToken);

    /// <summary>
    /// Gets an employee's onboarding. Open to HR, the employee and their manager.
    /// </summary>
    /// <param name="employeeId">The employee ID.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>An API response with the onboarding, if any, and whether one can be started.</returns>
    [HttpGet("employee/{employeeId:guid}")]
    [Authorize]
    public async Task<ApiResponse<EmployeeOnboardingDto>> GetEmployeeOnboarding(Guid employeeId, CancellationToken cancellationToken = default)
        => await _mediator.Send(new GetEmployeeOnboardingQuery(employeeId), cancellationToken);

    /// <summary>
    /// Gets the signed-in employee's onboarding.
    /// </summary>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>An API response with the onboarding, if any.</returns>
    [HttpGet("me")]
    [Authorize]
    public async Task<ApiResponse<EmployeeOnboardingDto>> GetMyOnboarding(CancellationToken cancellationToken = default)
        => await _mediator.Send(new GetMyOnboardingQuery(), cancellationToken);

    /// <summary>
    /// Adds an item to one employee's onboarding.
    /// </summary>
    /// <param name="id">The onboarding ID.</param>
    /// <param name="body">The details.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>An API response with the onboarding and its items.</returns>
    [HttpPost("{id:guid}/items")]
    [Authorize(Policy = PolicyNames.Onboarding.Manage)]
    public async Task<ApiResponse<OnboardingDetailDto>> AddItem(Guid id, [FromBody] OnboardingItemRequest body, CancellationToken cancellationToken = default)
        => await _mediator.Send(new AddOnboardingItemCommand(id, body.Title, body.Description, body.Owner, body.IsMandatory, body.DueDate, body.DocumentType), cancellationToken);

    /// <summary>
    /// Cancels an onboarding in progress.
    /// </summary>
    /// <param name="id">The onboarding ID.</param>
    /// <param name="body">The details.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>An API response with the onboarding and its items.</returns>
    [HttpPost("{id:guid}/cancel")]
    [Authorize(Policy = PolicyNames.Onboarding.Manage)]
    public async Task<ApiResponse<OnboardingDetailDto>> Cancel(Guid id, [FromBody] CancelOnboardingRequest body, CancellationToken cancellationToken = default)
        => await _mediator.Send(new CancelOnboardingCommand(id, body.Reason), cancellationToken);

    #endregion

    #region Items
    /// <summary>
    /// Marks an item done; for a document, accepts it. HR, or the employee or manager for their own tasks.
    /// </summary>
    /// <param name="itemId">The onboarding item ID.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>An API response with the onboarding and its items.</returns>
    [HttpPost("items/{itemId:guid}/complete")]
    [Authorize]
    public async Task<ApiResponse<OnboardingDetailDto>> CompleteItem(Guid itemId, CancellationToken cancellationToken = default)
        => await _mediator.Send(new MoveOnboardingItemCommand(itemId, OnboardingItemMove.Complete, null), cancellationToken);

    /// <summary>
    /// Sends a handed-in document back with a reason.
    /// </summary>
    /// <param name="itemId">The onboarding item ID.</param>
    /// <param name="body">The details.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>An API response with the onboarding and its items.</returns>
    [HttpPost("items/{itemId:guid}/send-back")]
    [Authorize(Policy = PolicyNames.Onboarding.Manage)]
    public async Task<ApiResponse<OnboardingDetailDto>> SendBackItem(Guid itemId, [FromBody] OnboardingItemNoteRequest body, CancellationToken cancellationToken = default)
        => await _mediator.Send(new MoveOnboardingItemCommand(itemId, OnboardingItemMove.SendBack, body.Note), cancellationToken);

    /// <summary>
    /// Marks an optional item as not needed, with a reason.
    /// </summary>
    /// <param name="itemId">The onboarding item ID.</param>
    /// <param name="body">The details.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>An API response with the onboarding and its items.</returns>
    [HttpPost("items/{itemId:guid}/waive")]
    [Authorize(Policy = PolicyNames.Onboarding.Manage)]
    public async Task<ApiResponse<OnboardingDetailDto>> WaiveItem(Guid itemId, [FromBody] OnboardingItemNoteRequest body, CancellationToken cancellationToken = default)
        => await _mediator.Send(new MoveOnboardingItemCommand(itemId, OnboardingItemMove.Waive, body.Note), cancellationToken);

    /// <summary>
    /// Opens a done or waived item again.
    /// </summary>
    /// <param name="itemId">The onboarding item ID.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>An API response with the onboarding and its items.</returns>
    [HttpPost("items/{itemId:guid}/reopen")]
    [Authorize(Policy = PolicyNames.Onboarding.Manage)]
    public async Task<ApiResponse<OnboardingDetailDto>> ReopenItem(Guid itemId, CancellationToken cancellationToken = default)
        => await _mediator.Send(new MoveOnboardingItemCommand(itemId, OnboardingItemMove.Reopen, null), cancellationToken);

    /// <summary>
    /// Hands in (or replaces) the document of an item. HR, or the employee for their own documents.
    /// </summary>
    /// <param name="itemId">The onboarding item ID.</param>
    /// <param name="form">The document file.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>An API response with the onboarding and its items.</returns>
    [HttpPost("items/{itemId:guid}/document")]
    [Authorize]
    [Consumes("multipart/form-data")]
    [RequestSizeLimit(MaxRequestBytes)]
    [RequestFormLimits(MultipartBodyLengthLimit = MaxRequestBytes)]
    public async Task<ApiResponse<OnboardingDetailDto>> UploadDocument(Guid itemId, [FromForm] UploadOnboardingDocumentForm form, CancellationToken cancellationToken = default)
        => await _mediator.Send(new UploadOnboardingDocumentCommand(itemId, form.File.ToUploadedFile()), cancellationToken);

    /// <summary>
    /// Downloads the document handed in for an item. Open to HR and the employee.
    /// </summary>
    /// <param name="itemId">The onboarding item ID.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The file.</returns>
    [HttpGet("items/{itemId:guid}/document")]
    [Authorize]
    [ProducesResponseType(typeof(FileResult), StatusCodes.Status200OK, ContentTypes.Pdf, ContentTypes.Jpeg, ContentTypes.Png)]
    public async Task<IActionResult> GetDocument(Guid itemId, CancellationToken cancellationToken = default)
        => this.ToFileResult(await _mediator.Send(new GetOnboardingDocumentQuery(itemId), cancellationToken));
    #endregion
}
