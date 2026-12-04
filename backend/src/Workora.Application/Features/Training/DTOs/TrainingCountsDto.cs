namespace Workora.Application.Features.Training.DTOs;

/// <summary>Headline numbers of the company's training.</summary>
public record TrainingCountsDto(int Upcoming, int Running, int Drafts, int CompletedThisYear);
