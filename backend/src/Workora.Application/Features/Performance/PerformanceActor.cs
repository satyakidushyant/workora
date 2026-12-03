using Workora.Application.Common;
using Workora.Application.Common.Interfaces;
using Workora.Domain.Entities;
using Workora.Domain.Enums;
using Workora.Domain.Interfaces;

namespace Workora.Application.Features.Performance;

/// <summary>What the signed-in user can do with a review.</summary>
public record AppraisalActionsDto(bool SelfReview, bool ManagerReview, bool SkipSelfReview, bool ReturnToManager, bool Finalize,
    bool ChangeReviewer, bool Remove);

/// <summary>What the signed-in user can do with a goal.</summary>
public record GoalActionsDto(bool Edit, bool Progress, bool Cancel);

/// <summary>The signed-in user as far as performance goes.</summary>
/// <param name="EmployeeId">Their employee record, if any.</param>
/// <param name="Name">Their name, for reviews and goals.</param>
/// <param name="IsHr">Holds performance.manage: cycles, every review and goal of the company.</param>
/// <param name="IsManager">Holds performance.view: reviews and goals of direct reports.</param>
public record PerformanceActor(int? EmployeeId, string Name, bool IsHr, bool IsManager)
{
    /// <summary>The review is about this user.</summary>
    public bool IsSubject(Appraisal a) => EmployeeId.HasValue && a.EmployeeId == EmployeeId;

    /// <summary>This user writes the manager review.</summary>
    public bool IsReviewer(Appraisal a) => EmployeeId.HasValue && a.ReviewerEmployeeId == EmployeeId;

    /// <summary>May open the review.</summary>
    public bool CanSee(Appraisal a) => IsHr || IsSubject(a) || IsReviewer(a);

    /// <summary>May read the manager review and final rating (the employee only once it is final).</summary>
    public bool SeesOutcome(Appraisal a) => IsHr && !IsSubject(a) || IsReviewer(a) || a.Status == AppraisalStatus.Finalized;

    /// <summary>Allowed steps for this user on this review.</summary>
    public AppraisalActionsDto Actions(Appraisal a)
    {
        var open = a.Cycle?.IsOpen ?? true;
        var hr = IsHr && !IsSubject(a);
        return new AppraisalActionsDto(
            SelfReview: open && IsSubject(a) && a.Status == AppraisalStatus.PendingSelfReview,
            ManagerReview: open && !IsSubject(a) && (IsReviewer(a) || hr) && a.Status == AppraisalStatus.PendingManagerReview,
            SkipSelfReview: open && hr && a.Status == AppraisalStatus.PendingSelfReview,
            ReturnToManager: open && hr && a.Status == AppraisalStatus.ReadyToFinalize,
            Finalize: open && hr && a.Status == AppraisalStatus.ReadyToFinalize,
            ChangeReviewer: open && hr && a.Status is AppraisalStatus.PendingSelfReview or AppraisalStatus.PendingManagerReview,
            Remove: open && hr && a.Status != AppraisalStatus.Finalized);
    }

    /// <summary>The goal is this user's own.</summary>
    public bool OwnsGoal(Goal g) => EmployeeId.HasValue && g.EmployeeId == EmployeeId;

    /// <summary>Manages the goal's employee.</summary>
    public bool ManagesGoal(Goal g) => IsManager && EmployeeId.HasValue && g.Employee?.ManagerId == EmployeeId;

    /// <summary>May see the goal.</summary>
    public bool CanSee(Goal g) => IsHr || OwnsGoal(g) || ManagesGoal(g);

    /// <summary>Allowed steps for this user on this goal.</summary>
    public GoalActionsDto Actions(Goal g)
    {
        var can = CanSee(g) && g.Status != GoalStatus.Cancelled;
        return new GoalActionsDto(can, can, can);
    }

    /// <summary>For whom this user may set a goal.</summary>
    public bool MaySetGoalFor(Employee e) => IsHr || e.Id == EmployeeId || (IsManager && EmployeeId.HasValue && e.ManagerId == EmployeeId);
}

/// <summary>Works out the signed-in <see cref="PerformanceActor"/>.</summary>
public sealed class PerformanceActorResolver : IPerformanceActorResolver
{
    private readonly ISelfServiceEmployeeResolver _self;
    private readonly ICurrentUserService _currentUser;
    private readonly IUserRepository _users;

    /// <summary>Initializes a new instance of the <see cref="PerformanceActorResolver"/> class.</summary>
    public PerformanceActorResolver(ISelfServiceEmployeeResolver self, ICurrentUserService currentUser, IUserRepository users)
    {
        _self = self;
        _currentUser = currentUser;
        _users = users;
    }

    /// <summary>The signed-in user.</summary>
    public async Task<PerformanceActor> ResolveAsync(CancellationToken cancellationToken)
    {
        var (employee, _) = await _self.ResolveAsync(cancellationToken);
        string name;
        if (employee != null) name = $"{employee.FirstName} {employee.LastName}".Trim();
        else
        {
            var user = _currentUser.UserId.HasValue ? await _users.GetByUuidAsync(_currentUser.UserId.Value, cancellationToken) : null;
            name = user != null ? $"{user.FirstName} {user.LastName}".Trim() : "HR";
        }
        return new PerformanceActor(employee?.Id, name,
            _currentUser.HasPermission("performance.manage"), _currentUser.HasPermission("performance.view"));
    }
}
