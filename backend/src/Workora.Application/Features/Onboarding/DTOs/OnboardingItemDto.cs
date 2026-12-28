using Workora.Application.Features.Onboarding.Common;
using Workora.Domain.Entities;
using Workora.Domain.Enums;

namespace Workora.Application.Features.Onboarding.DTOs;

/// <summary>One item of an employee's onboarding.</summary>
public record OnboardingItemDto(Guid Id, string Title, string? Description, OnboardingOwner Owner, bool IsMandatory, DateOnly DueDate,
    OnboardingDocument? DocumentType, OnboardingItemStatus Status, bool HasFile, string? FileName, DateTimeOffset? SubmittedAt, string? Note,
    string? CompletedByName, DateTimeOffset? CompletedAt, bool IsOverdue, OnboardingItemActionsDto Actions)
{
    /// <summary>Maps an item of an onboarding.</summary>
    public static OnboardingItemDto From(Domain.Entities.Onboarding o, OnboardingItem i, OnboardingActor actor, DateOnly today) =>
        new(i.Uuid, i.Title, i.Description, i.Owner, i.IsMandatory, i.DueDate, i.DocumentType, i.Status, i.HasFile, i.FileName, i.SubmittedAt,
            i.Note, i.CompletedByName, i.CompletedAt, o.IsOpen && i.IsOverdue(today), actor.Actions(o, i));
}
