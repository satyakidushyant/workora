using Workora.Domain.Entities;
using Workora.Domain.Enums;
using Workora.Domain.Interfaces;

namespace Workora.Application.Features.Performance;

/// <summary>Reviews by status in a cycle.</summary>
public record CycleCountsDto(int Total, int SelfReview, int ManagerReview, int ReadyToFinalize, int Finalized)
{
    /// <summary>Maps counts.</summary>
    public static CycleCountsDto From(CycleCounts c) => new(c.Total, c.SelfReview, c.ManagerReview, c.ReadyToFinalize, c.Finalized);
}

/// <summary>A review cycle.</summary>
public record CycleDto(int Id, string Name, DateOnly PeriodStart, DateOnly PeriodEnd, DateOnly DueDate, PerformanceCycleStatus Status,
    DateTimeOffset? ClosedAt, CycleCountsDto Counts)
{
    /// <summary>Maps a cycle.</summary>
    public static CycleDto From(PerformanceCycle c, CycleCounts counts) =>
        new(c.Id, c.Name, c.PeriodStart, c.PeriodEnd, c.DueDate, c.Status, c.ClosedAt, CycleCountsDto.From(counts));
}

/// <summary>A cycle with every review in it.</summary>
public record CycleDetailDto(CycleDto Cycle, IReadOnlyList<AppraisalDto> Appraisals);

/// <summary>One employee's review, with the parts this user may read.</summary>
public record AppraisalDto(
    int Id,
    int CycleId,
    string CycleName,
    PerformanceCycleStatus CycleStatus,
    DateOnly PeriodStart,
    DateOnly PeriodEnd,
    DateOnly DueDate,
    int EmployeeId,
    string EmployeeCode,
    string EmployeeName,
    int? ReviewerEmployeeId,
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
        return new AppraisalDto(a.Id, a.CycleId, a.Cycle?.Name ?? string.Empty, a.Cycle?.Status ?? PerformanceCycleStatus.Open,
            a.Cycle?.PeriodStart ?? default, a.Cycle?.PeriodEnd ?? default, a.Cycle?.DueDate ?? default,
            a.EmployeeId, a.Employee?.EmployeeCode ?? string.Empty, NameOf(a.Employee),
            a.ReviewerEmployeeId, a.Reviewer != null ? NameOf(a.Reviewer) : null,
            a.Status, a.SelfReviewRating, a.SelfReviewComments, a.SelfReviewedAt, a.SelfReviewSkipped,
            outcome ? a.ManagerReviewRating : null, outcome ? a.ManagerReviewComments : null,
            outcome ? a.ManagerReviewedAt : null, outcome ? a.ManagerReviewedByName : null,
            outcome ? a.FinalRating : null, outcome ? a.FinalComments : null, outcome ? a.FinalizedAt : null, outcome ? a.FinalizedByName : null,
            actor.IsSubject(a), actor.Actions(a));
    }
}

/// <summary>Reviews in a list.</summary>
public record AppraisalPageDto(IReadOnlyList<AppraisalDto> Items, int TotalCount, int PageNumber, int PageSize);

/// <summary>A goal.</summary>
public record GoalDto(
    int Id,
    int EmployeeId,
    string EmployeeCode,
    string EmployeeName,
    string Title,
    string? Description,
    DateOnly TargetDate,
    bool IsOverdue,
    int Progress,
    GoalStatus Status,
    string? ProgressNote,
    DateTimeOffset? ProgressUpdatedAt,
    DateTimeOffset? CompletedAt,
    string SetByName,
    DateTimeOffset CreatedAt,
    bool IsMine,
    GoalActionsDto Actions)
{
    /// <summary>Maps a goal loaded with its employee.</summary>
    public static GoalDto From(Goal g, PerformanceActor actor, DateOnly today) => new(
        g.Id, g.EmployeeId, g.Employee?.EmployeeCode ?? string.Empty,
        g.Employee != null ? $"{g.Employee.FirstName} {g.Employee.LastName}".Trim() : string.Empty,
        g.Title, g.Description, g.TargetDate, g.Status == GoalStatus.InProgress && g.TargetDate < today,
        g.ProgressPercentage, g.Status, g.ProgressNote, g.ProgressUpdatedAt, g.CompletedAt, g.SetByName, g.CreatedAt,
        actor.OwnsGoal(g), actor.Actions(g));
}

/// <summary>Goals in a list.</summary>
public record GoalPageDto(IReadOnlyList<GoalDto> Items, int TotalCount, int PageNumber, int PageSize);
