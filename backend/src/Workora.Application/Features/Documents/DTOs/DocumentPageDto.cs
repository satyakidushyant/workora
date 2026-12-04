namespace Workora.Application.Features.Documents.DTOs;

/// <summary>A page of documents with the headline numbers (zero for callers who do not manage documents).</summary>
public record DocumentPageDto(IReadOnlyList<DocumentDto> Items, int TotalCount, int PageNumber, int PageSize, DocumentCountsDto Counts);
