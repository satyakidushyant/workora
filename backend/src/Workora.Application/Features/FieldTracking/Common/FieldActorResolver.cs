using Workora.Application.Common;
using Workora.Application.Common.Interfaces;
using Workora.Shared.Constants.Authorization;

namespace Workora.Application.Features.FieldTracking.Common;

/// <summary>Works out the signed-in user as a <see cref="FieldActor"/>.</summary>
public sealed class FieldActorResolver : IFieldActorResolver
{
    private readonly ISelfServiceEmployeeResolver _self;
    private readonly ICurrentUserService _currentUser;

    /// <summary>Initializes a new instance of the <see cref="FieldActorResolver"/> class.</summary>
    public FieldActorResolver(ISelfServiceEmployeeResolver self, ICurrentUserService currentUser)
    {
        _self = self;
        _currentUser = currentUser;
    }

    /// <inheritdoc />
    public async Task<FieldActor> ResolveAsync(CancellationToken cancellationToken)
    {
        var (employee, _) = await _self.ResolveAsync(cancellationToken);
        return new FieldActor(employee?.Id, _currentUser.HasPermission(PolicyNames.Field.Manage), _currentUser.HasPermission(PolicyNames.Field.View));
    }
}
