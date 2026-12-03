using Workora.Application.Common;
using Workora.Application.Common.Interfaces;
using Workora.Domain.Interfaces;
using Workora.Shared.Constants.Authorization;

namespace Workora.Application.Features.Performance.Common;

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
            _currentUser.HasPermission(PolicyNames.Performance.Manage), _currentUser.HasPermission(PolicyNames.Performance.View));
    }
}
