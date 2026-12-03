namespace Workora.Application.Features.Performance.DTOs;

/// <summary>What the signed-in user can do with a review.</summary>
public record AppraisalActionsDto(bool SelfReview, bool ManagerReview, bool SkipSelfReview, bool ReturnToManager, bool Finalize,
    bool ChangeReviewer, bool Remove);
