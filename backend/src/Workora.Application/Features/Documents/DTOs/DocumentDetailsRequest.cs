using Workora.Domain.Enums;

namespace Workora.Application.Features.Documents.DTOs;

/// <summary>Body of changing a document's details.</summary>
public record DocumentDetailsRequest(string Title, DocumentCategory Category, DateOnly? IssueDate, DateOnly? ExpiryDate, bool IsShared);
