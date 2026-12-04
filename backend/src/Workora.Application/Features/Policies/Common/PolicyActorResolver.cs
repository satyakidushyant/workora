using Workora.Application.Common;
using Workora.Application.Common.Interfaces;
using Workora.Domain.Interfaces;
using Workora.Shared.Constants.Authorization;

namespace Workora.Application.Features.Policies.Common;

/// <summary>Works out the signed-in <see cref="PolicyActor"/>.</summary>
public sealed class PolicyActorResolver : IPolicyActorResolver
{
    private readonly ISelfServiceEmployeeResolver _self;
    private readonly ICurrentUserService _currentUser;
    private readonly IUserRepository _users;

    /// <summary>Initializes a new instance of the <see cref="PolicyActorResolver"/> class.</summary>
    public PolicyActorResolver(ISelfServiceEmployeeResolver self, ICurrentUserService currentUser, IUserRepository users)
    {
        _self = self;
        _currentUser = currentUser;
        _users = users;
    }

    /// <summary>The signed-in user.</summary>
    public async Task<PolicyActor> ResolveAsync(CancellationToken cancellationToken)
    {
        var (employee, _) = await _self.ResolveAsync(cancellationToken);
        var user = employee == null && _currentUser.UserId.HasValue ? await _users.GetByUuidAsync(_currentUser.UserId.Value, cancellationToken) : null;
        var name = employee != null ? $"{employee.FirstName} {employee.LastName}".Trim()
            : user != null ? $"{user.FirstName} {user.LastName}".Trim() : "HR";
        return new PolicyActor(employee?.Id, name,
            _currentUser.HasPermission(PolicyNames.Policies.View),
            _currentUser.HasPermission(PolicyNames.Policies.Manage));
    }
}
