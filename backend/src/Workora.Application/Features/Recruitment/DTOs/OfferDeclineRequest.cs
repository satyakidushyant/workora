namespace Workora.Application.Features.Recruitment.DTOs;

/// <summary>Body to decline through the offer link.</summary>
public record OfferDeclineRequest(string Token, string? Reason);
