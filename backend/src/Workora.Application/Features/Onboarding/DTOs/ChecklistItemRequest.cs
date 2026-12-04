using Workora.Domain.Enums;

namespace Workora.Application.Features.Onboarding.DTOs;

/// <summary>Body for adding or changing a checklist item.</summary>
public record ChecklistItemRequest(string Title, string? Description, OnboardingOwner Owner, bool IsMandatory, int DueDays, OnboardingDocument? DocumentType);
