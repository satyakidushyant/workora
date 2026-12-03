using Workora.Application.Common;
using Workora.Application.Common.Interfaces;
using Workora.Domain.Interfaces;
using Workora.Shared.Constants.Authorization;

namespace Workora.Application.Features.Helpdesk.Common;

/// <summary>Works out the signed-in <see cref="HelpdeskActor"/>.</summary>
public sealed class HelpdeskActorResolver : IHelpdeskActorResolver
{
    private readonly ISelfServiceEmployeeResolver _self;
    private readonly ICurrentUserService _currentUser;
    private readonly IUserRepository _users;

    /// <summary>Initializes a new instance of the <see cref="HelpdeskActorResolver"/> class.</summary>
    public HelpdeskActorResolver(ISelfServiceEmployeeResolver self, ICurrentUserService currentUser, IUserRepository users)
    {
        _self = self;
        _currentUser = currentUser;
        _users = users;
    }

    /// <summary>The signed-in user.</summary>
    public async Task<HelpdeskActor> ResolveAsync(CancellationToken cancellationToken)
    {
        var (employee, _) = await _self.ResolveAsync(cancellationToken);
        var user = _currentUser.UserId.HasValue ? await _users.GetByUuidAsync(_currentUser.UserId.Value, cancellationToken) : null;
        var name = employee != null ? $"{employee.FirstName} {employee.LastName}".Trim()
            : user != null ? $"{user.FirstName} {user.LastName}".Trim() : "Someone";
        return new HelpdeskActor(employee?.Id, user?.Id ?? 0, name, _currentUser.HasPermission(PolicyNames.Helpdesk.Manage));
    }
}
