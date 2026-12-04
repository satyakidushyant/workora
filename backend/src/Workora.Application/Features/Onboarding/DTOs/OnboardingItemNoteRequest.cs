namespace Workora.Application.Features.Onboarding.DTOs;

/// <summary>Body for sending back or waiving an item: the reason.</summary>
public record OnboardingItemNoteRequest(string? Note);
