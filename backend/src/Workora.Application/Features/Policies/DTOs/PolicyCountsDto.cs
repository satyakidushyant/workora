namespace Workora.Application.Features.Policies.DTOs;

/// <summary>Headline numbers: policies by status (HR only) and how many wait for the caller's acknowledgment.</summary>
public record PolicyCountsDto(int Published, int Drafts, int Archived, int ToAcknowledge);
