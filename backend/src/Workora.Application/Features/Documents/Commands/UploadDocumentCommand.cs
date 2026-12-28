using MediatR;
using Workora.Application.Common.Models;
using Workora.Application.Features.Documents.DTOs;
using Workora.Domain.Enums;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Documents.Commands;

/// <summary>Uploads a document about an employee, or a company document when <c>EmployeeId</c> is null.</summary>
public record UploadDocumentCommand(Guid? EmployeeId, string Title, DocumentCategory Category, DateOnly? IssueDate, DateOnly? ExpiryDate, bool IsShared,
    UploadedFile? File) : IRequest<ApiResponse<DocumentDto>>;
