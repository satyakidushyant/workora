namespace Workora.Application.Features.Documents.DTOs;

/// <summary>An employee's documents and whether the caller may add one.</summary>
public record EmployeeDocumentsDto(IReadOnlyList<DocumentDto> Documents, bool CanUpload);
