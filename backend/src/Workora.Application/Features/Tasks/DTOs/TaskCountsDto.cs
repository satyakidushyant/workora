namespace Workora.Application.Features.Tasks.DTOs;

/// <summary>Open, in-review and overdue counts.</summary>
public record TaskCountsDto(int Open, int InReview, int Overdue);
