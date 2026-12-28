using MediatR;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Documents.Commands;

/// <summary>Removes a document.</summary>
public record DeleteDocumentCommand(Guid Id) : IRequest<ApiResponse<bool>>;
