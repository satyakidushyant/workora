namespace Workora.Application.Features.Recruitment.DTOs;

/// <summary>A page of offers.</summary>
public record OfferPageDto(IReadOnlyList<OfferDto> Items, int TotalCount, int PageNumber, int PageSize);
