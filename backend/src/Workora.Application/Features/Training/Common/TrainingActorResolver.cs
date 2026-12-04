using Workora.Application.Common.Interfaces;
using Workora.Application.Common;
using Workora.Domain.Interfaces;
using Workora.Shared.Constants.Authorization;

namespace Workora.Application.Features.Training.Common;

/// <summary>Works out the signed-in <see cref="TrainingActor"/>.</summary>
public sealed class TrainingActorResolver : ITrainingActorResolver
{
    private readonly ISelfServiceEmployeeResolver _self;
    private readonly ICurrentUserService _currentUser;
    private readonly IUserRepository _users;
    private readonly IEmployeeRepository _employees;

    /// <summary>Initializes a new instance of the <see cref="TrainingActorResolver"/> class.</summary>
    public TrainingActorResolver(ISelfServiceEmployeeResolver self, ICurrentUserService currentUser, IUserRepository users, IEmployeeRepository employees)
    {
        _self = self;
        _currentUser = currentUser;
        _users = users;
        _employees = employees;
    }

    /// <summary>The signed-in user.</summary>
    public async Task<TrainingActor> ResolveAsync(CancellationToken cancellationToken)
    {
        var (employee, _) = await _self.ResolveAsync(cancellationToken);
        var user = employee == null && _currentUser.UserId.HasValue ? await _users.GetByUuidAsync(_currentUser.UserId.Value, cancellationToken) : null;
        var name = employee != null ? $"{employee.FirstName} {employee.LastName}".Trim()
            : user != null ? $"{user.FirstName} {user.LastName}".Trim() : "HR";
        var reports = employee != null
            ? (await _employees.GetDirectReportsAsync(employee.Id, cancellationToken)).Select(e => e.Id).ToHashSet()
            : new HashSet<int>();
        return new TrainingActor(employee?.Id, name,
            _currentUser.HasPermission(PolicyNames.Training.View),
            _currentUser.HasPermission(PolicyNames.Training.Manage),
            reports);
    }
}
