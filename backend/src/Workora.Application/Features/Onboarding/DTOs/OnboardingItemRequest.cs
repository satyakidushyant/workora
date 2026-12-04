using Workora.Domain.Enums;

namespace Workora.Application.Features.Onboarding.DTOs;

/// <summary>Body for adding an item to one employee's onboarding.</summary>
public record OnboardingItemRequest(string Title, string? Description, OnboardingOwner Owner, bool IsMandatory, DateOnly DueDate, OnboardingDocument? DocumentType);
