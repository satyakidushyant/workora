using Workora.Application.Common;
using Workora.Application.Common.Interfaces;
using Workora.Domain.Interfaces;
using Workora.Shared.Constants.Authorization;

namespace Workora.Application.Features.Tasks.Common;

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
            _currentUser.HasPermission("tasks.manage"), _currentUser.HasPermission(PolicyNames.Tasks.Create));
    }
}
