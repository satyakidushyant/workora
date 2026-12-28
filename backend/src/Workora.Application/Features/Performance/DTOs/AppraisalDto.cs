using Workora.Application.Features.Performance.Common;
using Workora.Domain.Entities;
using Workora.Domain.Enums;

namespace Workora.Application.Features.Performance.DTOs;

/// <summary>One employee's review, with the parts this user may read.</summary>
public record AppraisalDto(
    Guid Id,
    Guid CycleId,
    string CycleName,
    PerformanceCycleStatus CycleStatus,
    DateOnly PeriodStart,
    DateOnly PeriodEnd,
    DateOnly DueDate,
    Guid EmployeeId,
    string EmployeeCode,
    string EmployeeName,
    Guid? ReviewerEmployeeId,
    string? ReviewerName,
    AppraisalStatus Status,
    int? SelfRating,
    string? SelfComments,
    DateTimeOffset? SelfReviewedAt,
    bool SelfReviewSkipped,
    int? ManagerRating,
    string? ManagerComments,
    DateTimeOffset? ManagerReviewedAt,
    string? ManagerReviewedByName,
    int? FinalRating,
    string? FinalComments,
    DateTimeOffset? FinalizedAt,
    string? FinalizedByName,
    bool IsMine,
    AppraisalActionsDto Actions)
{
    private static string NameOf(Employee? e) => e == null ? string.Empty : $"{e.FirstName} {e.LastName}".Trim();

    /// <summary>Maps a review loaded with cycle, employee and reviewer.</summary>
    public static AppraisalDto From(Appraisal a, PerformanceActor actor)
    {
        var outcome = actor.SeesOutcome(a);
        return new AppraisalDto(a.Uuid, a.Cycle?.Uuid ?? Guid.Empty, a.Cycle?.Name ?? string.Empty, a.Cycle?.Status ?? PerformanceCycleStatus.Open,
            a.Cycle?.PeriodStart ?? default, a.Cycle?.PeriodEnd ?? default, a.Cycle?.DueDate ?? default,
            a.Employee?.Uuid ?? Guid.Empty, a.Employee?.EmployeeCode ?? string.Empty, NameOf(a.Employee),
            a.Reviewer?.Uuid, a.Reviewer != null ? NameOf(a.Reviewer) : null,
            a.Status, a.SelfReviewRating, a.SelfReviewComments, a.SelfReviewedAt, a.SelfReviewSkipped,
            outcome ? a.ManagerReviewRating : null, outcome ? a.ManagerReviewComments : null,
            outcome ? a.ManagerReviewedAt : null, outcome ? a.ManagerReviewedByName : null,
            outcome ? a.FinalRating : null, outcome ? a.FinalComments : null, outcome ? a.FinalizedAt : null, outcome ? a.FinalizedByName : null,
            actor.IsSubject(a), actor.Actions(a));
    }
}
