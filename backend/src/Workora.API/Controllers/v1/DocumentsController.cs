using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Workora.Application.Features.Documents.Commands.CreateDocument;
using Workora.Application.Features.Documents.Commands.DeleteDocument;
using Workora.Application.Features.Documents.DTOs;
using Workora.Application.Features.Documents.Queries.GetDocumentById;
using Workora.Application.Features.Documents.Queries.GetDocumentsList;
using Workora.Shared.Responses;
using Workora.Application.Features.Documents.Queries.DownloadDocument;
using Workora.Application.Features.Documents.Queries.GetExpiringDocuments;

using Workora.API.Filters;
using Workora.Shared.Constants;

namespace Workora.API.Controllers.v1;

/// <summary>
/// Controller for corporate policies, employee attachments, certificates, and compliance documents.
/// </summary>
[ApiController]
[Route("api/v1/documents")]
[RequiresModule(ModuleCodes.Documents)]
public class DocumentsController : ControllerBase
{
    private readonly IMediator _mediator;

    /// <summary>
    /// Initializes a new instance of the <see cref="DocumentsController"/> class.
    /// </summary>
    /// <param name="mediator">The mediator instance.</param>
    public DocumentsController(IMediator mediator)
    {
        _mediator = mediator;
    }

    /// <summary>
    /// Gets a paginated list of organizational and employee documents.
    /// </summary>
    /// <param name="query">Filter criteria.</param>
    /// <returns>A paginated list of documents.</returns>
    [HttpGet]
    [Authorize(Policy = PolicyNames.Documents.View)]
    public async Task<ApiResponse<PagedResponse<DocumentDto>>> GetDocuments([FromQuery] GetDocumentsListQuery query, CancellationToken cancellationToken = default)
        => await _mediator.Send(query, cancellationToken);

    /// <summary>
    /// Gets details for a document record.
    /// </summary>
    /// <param name="id">The document ID.</param>
    /// <returns>The document metadata.</returns>
    [HttpGet("{id:int}")]
    [Authorize(Policy = PolicyNames.Documents.View)]
    public async Task<ApiResponse<DocumentDto>> GetDocumentById(int id, CancellationToken cancellationToken = default)
        => await _mediator.Send(new GetDocumentByIdQuery(id), cancellationToken);

    /// <summary>
    /// Records an uploaded document and its storage path.
    /// </summary>
    /// <param name="command">The document creation command payload.</param>
    /// <returns>The created document record.</returns>
    [HttpPost]
    [Authorize(Policy = PolicyNames.Documents.Manage)]
    public async Task<ApiResponse<DocumentDto>> CreateDocument([FromBody] CreateDocumentCommand command, CancellationToken cancellationToken = default)
        => await _mediator.Send(command, cancellationToken);

    /// <summary>
    /// Deletes a document record.
    /// </summary>
    /// <param name="id">The document ID.</param>
    /// <returns>A confirmation response.</returns>
    [HttpDelete("{id:int}")]
    [Authorize(Policy = PolicyNames.Documents.Manage)]
    public async Task<ApiResponse<bool>> DeleteDocument(int id, CancellationToken cancellationToken = default)
        => await _mediator.Send(new DeleteDocumentCommand(id), cancellationToken);

    /// <summary>
    /// Gets a secure download link for a document.
    /// </summary>
    /// <param name="id">The document ID.</param>
    /// <returns>Secure download payload.</returns>
    [HttpGet("{id:int}/download")]
    [Authorize(Policy = PolicyNames.Documents.View)]
    public async Task<ApiResponse<DocumentDownloadDto>> DownloadDocument(int id, CancellationToken cancellationToken = default)
        => await _mediator.Send(new DownloadDocumentQuery(id), cancellationToken);

    /// <summary>
    /// Retrieves documents expiring in the next 30 days.
    /// </summary>
    /// <param name="companyId">Company identifier.</param>
    /// <returns>List of expiring documents.</returns>
    [HttpGet("expiring")]
    [Authorize(Policy = PolicyNames.Documents.View)]
    public async Task<ApiResponse<IReadOnlyList<DocumentDto>>> GetExpiringDocuments([FromQuery] int companyId, CancellationToken cancellationToken = default)
        => await _mediator.Send(new GetExpiringDocumentsQuery(companyId), cancellationToken);
}
