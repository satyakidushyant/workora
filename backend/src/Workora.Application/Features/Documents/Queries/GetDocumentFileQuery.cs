using MediatR;
using Workora.Application.Features.Documents.DTOs;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Documents.Queries;

/// <summary>A document's file, for download (FR-34.4).</summary>
public record GetDocumentFileQuery(Guid Id) : IRequest<ApiResponse<DocumentFile>>;
