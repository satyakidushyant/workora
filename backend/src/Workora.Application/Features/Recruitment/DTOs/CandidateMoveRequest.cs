namespace Workora.Application.Features.Recruitment.DTOs;

/// <summary>Body of a candidate move: the reason (required to reject).</summary>
public record CandidateMoveRequest(string? Reason);
