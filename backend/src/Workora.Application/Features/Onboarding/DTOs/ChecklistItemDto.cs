using Workora.Domain.Entities;
using Workora.Domain.Enums;

namespace Workora.Application.Features.Onboarding.DTOs;

/// <summary>An item of the company's onboarding checklist.</summary>
public record ChecklistItemDto(Guid Id, string Title, string? Description, OnboardingOwner Owner, bool IsMandatory, int DueDays,
    OnboardingDocument? DocumentType, int SortOrder)
{
    /// <summary>Maps a checklist item.</summary>
    public static ChecklistItemDto From(OnboardingChecklist c) =>
        new(c.Uuid, c.Title, c.Description, c.Owner, c.IsMandatory, c.DueDays, c.DocumentType, c.SortOrder);
}
