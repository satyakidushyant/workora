using Workora.Application.Common;
using Workora.Application.Common.Interfaces;
using Workora.Domain.Interfaces;
using Workora.Shared.Constants.Authorization;

namespace Workora.Application.Features.Recruitment.Common;

/// <summary>Works out the signed-in <see cref="RecruitmentActor"/>.</summary>
public sealed class RecruitmentActorResolver : IRecruitmentActorResolver
{
    private readonly ISelfServiceEmployeeResolver _self;
    private readonly ICurrentUserService _currentUser;
    private readonly IUserRepository _users;

    /// <summary>Initializes a new instance of the <see cref="RecruitmentActorResolver"/> class.</summary>
    public RecruitmentActorResolver(ISelfServiceEmployeeResolver self, ICurrentUserService currentUser, IUserRepository users)
    {
        _self = self;
        _currentUser = currentUser;
        _users = users;
    }

    /// <summary>The signed-in user.</summary>
    public async Task<RecruitmentActor> ResolveAsync(CancellationToken cancellationToken)
    {
        var (employee, _) = await _self.ResolveAsync(cancellationToken);
        var user = _currentUser.UserId.HasValue ? await _users.GetByUuidAsync(_currentUser.UserId.Value, cancellationToken) : null;
        var name = employee != null ? $"{employee.FirstName} {employee.LastName}".Trim()
            : user != null ? $"{user.FirstName} {user.LastName}".Trim() : "Someone";
        return new RecruitmentActor(employee?.Id, user?.Id ?? 0, name,
            _currentUser.HasPermission(PolicyNames.Recruitment.View),
            _currentUser.HasPermission(PolicyNames.Recruitment.Create),
            _currentUser.HasPermission(PolicyNames.Recruitment.Manage),
            _currentUser.HasPermission(PolicyNames.Recruitment.Offer));
    }
}
