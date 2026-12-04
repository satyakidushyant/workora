using MediatR;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Documents.Commands;

/// <summary>Removes a document.</summary>
public record DeleteDocumentCommand(int Id) : IRequest<ApiResponse<bool>>;
