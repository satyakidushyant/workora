namespace Workora.Application.Features.Recruitment.DTOs;

/// <summary>What the caller may do with a candidate.</summary>
public record CandidateActionsDto(bool Edit, bool Screen, bool Shortlist, bool Reject, bool Withdraw, bool Reconsider, bool Schedule, bool Note, bool Offer, bool Hire);
