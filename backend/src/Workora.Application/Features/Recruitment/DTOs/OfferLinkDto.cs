namespace Workora.Application.Features.Recruitment.DTOs;

/// <summary>The candidate after an offer move; with the new link when the offer was sent or sent again.</summary>
public record OfferLinkDto(CandidateDetailDto Candidate, string? Link, DateTimeOffset? LinkExpiresAt);
