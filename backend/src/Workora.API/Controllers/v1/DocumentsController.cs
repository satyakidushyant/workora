using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MediatR;
using Workora.API.Extensions;
using Workora.API.Filters;
using Workora.API.Models;
using Workora.Application.Features.Documents.Commands;
using Workora.Application.Features.Documents.DTOs;
using Workora.Application.Features.Documents.Queries;
using Workora.Shared.Constants.Authorization;
using Workora.Shared.Constants.Domain;
using Workora.Shared.Constants.Infrastructure;
using Workora.Shared.Responses;

namespace Workora.API.Controllers.v1;

/// <summary>
/// Documents: employees' documents and company documents, their checks and expiry, and file downloads through the API.
/// </summary>
[ApiController]
[Route("api/v1/documents")]
[RequiresModule(ModuleCodes.Documents)]
public class DocumentsController : ControllerBase
{
    private const long MaxRequestBytes = DocumentLimits.MaxFileBytes + (1024 * 1024);

    private readonly IMediator _mediator;

    /// <summary>
    /// Initializes a new instance of the <see cref="DocumentsController"/> class.
    /// </summary>
    /// <param name="mediator">The mediator instance.</param>
    public DocumentsController(IMediator mediator)
    {
        _mediator = mediator;
    }

    #region Documents
    /// <summary>
    /// Lists the active company's documents with the headline numbers: everything for HR, the company documents shown to everyone otherwise.
    /// </summary>
    /// <param name="query">Employee, company only, category, status, expiry, search and paging.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>An API response with a page of documents.</returns>
    [HttpGet]
    [Authorize(Policy = PolicyNames.Documents.View)]
    public async Task<ApiResponse<DocumentPageDto>> GetDocuments([FromQuery] GetDocumentsQuery query, CancellationToken cancellationToken = default)
        => await _mediator.Send(query, cancellationToken);

    /// <summary>
    /// Uploads a document: HR for anyone or the company (verified), an employee for themselves (waits for HR).
    /// </summary>
    /// <param name="form">The details and the file.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>An API response with the document.</returns>
    [HttpPost]
    [Authorize]
    [Consumes("multipart/form-data")]
    [RequestSizeLimit(MaxRequestBytes)]
    [RequestFormLimits(MultipartBodyLengthLimit = MaxRequestBytes)]
    public async Task<ApiResponse<DocumentDto>> Upload([FromForm] UploadDocumentForm form, CancellationToken cancellationToken = default)
        => await _mediator.Send(new UploadDocumentCommand(form.EmployeeId, form.Title ?? string.Empty, form.Category, form.IssueDate, form.ExpiryDate, form.IsShared,
            form.File.ToUploadedFile()), cancellationToken);

    /// <summary>
    /// Gets a document the caller may see, with what they may do.
    /// </summary>
    /// <param name="id">The document ID.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>An API response with the document.</returns>
    [HttpGet("{id:guid}")]
    [Authorize]
    public async Task<ApiResponse<DocumentDto>> GetDocument(Guid id, CancellationToken cancellationToken = default)
        => await _mediator.Send(new GetDocumentQuery(id), cancellationToken);

    /// <summary>
    /// Changes a document's details. An employee's change goes back to HR for a check.
    /// </summary>
    /// <param name="id">The document ID.</param>
    /// <param name="body">The details.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>An API response with the document.</returns>
    [HttpPut("{id:guid}")]
    [Authorize]
    public async Task<ApiResponse<DocumentDto>> Update(Guid id, [FromBody] DocumentDetailsRequest body, CancellationToken cancellationToken = default)
        => await _mediator.Send(new UpdateDocumentCommand(id, body.Title, body.Category, body.IssueDate, body.ExpiryDate, body.IsShared), cancellationToken);

    /// <summary>
    /// Puts a new file in place of a document's file.
    /// </summary>
    /// <param name="id">The document ID.</param>
    /// <param name="form">The new file.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>An API response with the document.</returns>
    [HttpPost("{id:guid}/file")]
    [Authorize]
    [Consumes("multipart/form-data")]
    [RequestSizeLimit(MaxRequestBytes)]
    [RequestFormLimits(MultipartBodyLengthLimit = MaxRequestBytes)]
    public async Task<ApiResponse<DocumentDto>> ReplaceFile(Guid id, [FromForm] DocumentFileForm form, CancellationToken cancellationToken = default)
        => await _mediator.Send(new ReplaceDocumentFileCommand(id, form.File.ToUploadedFile()), cancellationToken);

    /// <summary>
    /// Downloads a document's file after the caller's access is checked (FR-34.4).
    /// </summary>
    /// <param name="id">The document ID.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The file.</returns>
    [HttpGet("{id:guid}/file")]
    [Authorize]
    [ProducesResponseType(typeof(FileResult), StatusCodes.Status200OK, ContentTypes.Pdf, ContentTypes.Jpeg, ContentTypes.Png)]
    public async Task<IActionResult> Download(Guid id, CancellationToken cancellationToken = default)
        => this.ToFileResult(await _mediator.Send(new GetDocumentFileQuery(id), cancellationToken));

    /// <summary>
    /// Marks an employee's document as checked.
    /// </summary>
    /// <param name="id">The document ID.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>An API response with the document.</returns>
    [HttpPost("{id:guid}/verify")]
    [Authorize(Policy = PolicyNames.Documents.Manage)]
    public async Task<ApiResponse<DocumentDto>> Verify(Guid id, CancellationToken cancellationToken = default)
        => await _mediator.Send(new ReviewDocumentCommand(id, true), cancellationToken);

    /// <summary>
    /// Sends a handed-in document back to the employee with a reason.
    /// </summary>
    /// <param name="id">The document ID.</param>
    /// <param name="body">The reason.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>An API response with the document.</returns>
    [HttpPost("{id:guid}/reject")]
    [Authorize(Policy = PolicyNames.Documents.Manage)]
    public async Task<ApiResponse<DocumentDto>> Reject(Guid id, [FromBody] RejectDocumentRequest body, CancellationToken cancellationToken = default)
        => await _mediator.Send(new ReviewDocumentCommand(id, false, body.Reason), cancellationToken);

    /// <summary>
    /// Removes a document: HR any, an employee their own until it is verified.
    /// </summary>
    /// <param name="id">The document ID.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>An API response.</returns>
    [HttpDelete("{id:guid}")]
    [Authorize]
    public async Task<ApiResponse<bool>> Delete(Guid id, CancellationToken cancellationToken = default)
        => await _mediator.Send(new DeleteDocumentCommand(id), cancellationToken);
    #endregion

    #region People
    /// <summary>
    /// The caller's own documents.
    /// </summary>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>An API response with the documents.</returns>
    [HttpGet("me")]
    [Authorize]
    public async Task<ApiResponse<EmployeeDocumentsDto>> GetMine(CancellationToken cancellationToken = default)
        => await _mediator.Send(new GetMyDocumentsQuery(), cancellationToken);

    /// <summary>
    /// An employee's documents, for HR and the employee.
    /// </summary>
    /// <param name="employeeId">The employee ID.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>An API response with the documents.</returns>
    [HttpGet("employee/{employeeId:guid}")]
    [Authorize]
    public async Task<ApiResponse<EmployeeDocumentsDto>> GetForEmployee(Guid employeeId, CancellationToken cancellationToken = default)
        => await _mediator.Send(new GetEmployeeDocumentsQuery(employeeId), cancellationToken);
    #endregion
}
