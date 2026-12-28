using MediatR;
using Workora.Application.Common.Models;
using Workora.Application.Features.Documents.DTOs;
using Workora.Domain.Enums;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Documents.Commands;

/// <summary>Changes a document's details.</summary>
public record UpdateDocumentCommand(Guid Id, string Title, DocumentCategory Category, DateOnly? IssueDate, DateOnly? ExpiryDate, bool IsShared)
    : IRequest<ApiResponse<DocumentDto>>;
