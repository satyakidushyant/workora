using MediatR;
using Workora.Application.Features.Documents.DTOs;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Documents.Queries;

/// <summary>One document.</summary>
public record GetDocumentQuery(int Id) : IRequest<ApiResponse<DocumentDto>>;
