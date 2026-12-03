using MediatR;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Documents.Commands;

/// <summary>
/// Command to soft-delete a document record.
/// </summary>
public record DeleteDocumentCommand(int Id) : IRequest<ApiResponse<bool>>;
