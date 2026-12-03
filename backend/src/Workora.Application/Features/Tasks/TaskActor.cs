using Workora.Application.Common;
using Workora.Application.Common.Interfaces;
using Workora.Domain.Entities;
using Workora.Domain.Enums;
using Workora.Domain.Interfaces;

namespace Workora.Application.Features.Tasks;

/// <summary>What the signed-in user can do with a task.</summary>
public record TaskActionsDto(bool Start, bool Pause, bool Submit, bool Complete, bool SendBack, bool Reopen, bool Cancel, bool Edit, bool Comment);

/// <summary>The signed-in user as far as tasks go.</summary>
/// <param name="EmployeeId">Their employee record, if any.</param>
/// <param name="UserUuid">Their user id (tasks store the creator's).</param>
/// <param name="UserId">Their numeric user id.</param>
/// <param name="Name">Their name, for comments and new tasks.</param>
/// <param name="IsHr">Holds tasks.manage: every task of the company.</param>
/// <param name="CanAssignTeam">Holds tasks.create: can give tasks to direct reports.</param>
public record TaskActor(int? EmployeeId, Guid? UserUuid, int UserId, string Name, bool IsHr, bool CanAssignTeam)
{
    /// <summary>Does the work.</summary>
    public bool IsAssignee(TaskItem t) => EmployeeId.HasValue && t.AssignedToEmployeeId == EmployeeId;

    /// <summary>Created the task, or is HR.</summary>
    public bool IsOwner(TaskItem t) => IsHr || (UserUuid.HasValue && t.CreatedBy == UserUuid);

    /// <summary>Manages the assignee.</summary>
    public bool ManagesAssignee(TaskItem t) => CanAssignTeam && EmployeeId.HasValue && t.AssignedToEmployee?.ManagerId == EmployeeId;

    /// <summary>May see the task.</summary>
    public bool CanSee(TaskItem t) => IsOwner(t) || IsAssignee(t) || ManagesAssignee(t);

    /// <summary>Allowed moves for this user on this task.</summary>
    public TaskActionsDto Actions(TaskItem t)
    {
        var assignee = IsAssignee(t);
        var self = t.IsSelfTask && assignee;
        var owner = IsOwner(t) || self;
        var open = t.IsOpen;
        return new TaskActionsDto(
            Start: assignee && t.Status == TaskItemStatus.ToDo,
            Pause: assignee && t.Status == TaskItemStatus.InProgress,
            Submit: assignee && !t.IsSelfTask && t.Status is TaskItemStatus.ToDo or TaskItemStatus.InProgress,
            Complete: (t.IsSelfTask && owner && open) || (!t.IsSelfTask && IsOwner(t) && !assignee && t.Status == TaskItemStatus.InReview),
            SendBack: !t.IsSelfTask && IsOwner(t) && !assignee && t.Status == TaskItemStatus.InReview,
            Reopen: owner && t.Status == TaskItemStatus.Completed,
            Cancel: owner && open,
            Edit: owner && open,
            Comment: CanSee(t));
    }

    /// <summary>Whom this user may give a task to.</summary>
    public bool MayAssignTo(Employee e) => IsHr || e.Id == EmployeeId || (CanAssignTeam && EmployeeId.HasValue && e.ManagerId == EmployeeId);
}

/// <summary>Works out the signed-in <see cref="TaskActor"/>.</summary>
public sealed class TaskActorResolver : ITaskActorResolver
{
    private readonly ISelfServiceEmployeeResolver _self;
    private readonly ICurrentUserService _currentUser;
    private readonly IUserRepository _users;

    /// <summary>Initializes a new instance of the <see cref="TaskActorResolver"/> class.</summary>
    public TaskActorResolver(ISelfServiceEmployeeResolver self, ICurrentUserService currentUser, IUserRepository users)
    {
        _self = self;
        _currentUser = currentUser;
        _users = users;
    }

    /// <summary>The signed-in user.</summary>
    public async Task<TaskActor> ResolveAsync(CancellationToken cancellationToken)
    {
        var (employee, _) = await _self.ResolveAsync(cancellationToken);
        var user = _currentUser.UserId.HasValue ? await _users.GetByUuidAsync(_currentUser.UserId.Value, cancellationToken) : null;
        var name = employee != null ? $"{employee.FirstName} {employee.LastName}".Trim()
            : user != null ? $"{user.FirstName} {user.LastName}".Trim() : "Someone";
        return new TaskActor(employee?.Id, _currentUser.UserId, user?.Id ?? 0, name,
            _currentUser.HasPermission("tasks.manage"), _currentUser.HasPermission("tasks.create"));
    }
}
