using MediatR;
using Workora.Application.Common.Models;
using Workora.Application.Features.Documents.DTOs;
using Workora.Domain.Enums;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Documents.Commands;

/// <summary>HR verifies a document, or sends it back with a reason.</summary>
public record ReviewDocumentCommand(Guid Id, bool Verify, string? Reason = null) : IRequest<ApiResponse<DocumentDto>>;
