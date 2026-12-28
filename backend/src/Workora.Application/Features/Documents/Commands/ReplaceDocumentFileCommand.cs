using MediatR;
using Workora.Application.Common.Models;
using Workora.Application.Features.Documents.DTOs;
using Workora.Domain.Enums;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Documents.Commands;

/// <summary>Puts a new file in place of a document's file.</summary>
public record ReplaceDocumentFileCommand(Guid Id, UploadedFile? File) : IRequest<ApiResponse<DocumentDto>>;
