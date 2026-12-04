namespace Workora.Application.Features.Policies.DTOs;

/// <summary>What the caller may do with a policy.</summary>
public record PolicyActionsDto(bool Edit, bool EditDraft, bool NewVersion, bool DiscardDraft, bool Publish, bool Archive, bool Restore, bool Delete,
    bool Acknowledge);
