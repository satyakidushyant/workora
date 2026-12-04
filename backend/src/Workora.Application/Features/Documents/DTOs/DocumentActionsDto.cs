namespace Workora.Application.Features.Documents.DTOs;

/// <summary>What the caller may do with a document.</summary>
public record DocumentActionsDto(bool Edit, bool ReplaceFile, bool Verify, bool Reject, bool Delete);
