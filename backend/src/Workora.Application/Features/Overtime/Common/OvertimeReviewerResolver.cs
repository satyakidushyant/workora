using MediatR;
using Workora.Application.Common;
using Workora.Application.Common.Interfaces;

namespace Workora.Application.Features.Overtime.Common;

/// <summary>Works out the signed-in user as an overtime reviewer.</summary>
public sealed class OvertimeReviewerResolver : IOvertimeReviewerResolver
{
    private readonly ISelfServiceEmployeeResolver _self;
    private readonly ICurrentUserService _currentUser;

    /// <summary>Initializes a new instance of the <see cref="OvertimeReviewerResolver"/> class.</summary>
    public OvertimeReviewerResolver(ISelfServiceEmployeeResolver self, ICurrentUserService currentUser)
    {
        _self = self;
        _currentUser = currentUser;
    }

    /// <summary>The signed-in user as a reviewer.</summary>
    public async Task<OvertimeReviewer> ResolveAsync(CancellationToken cancellationToken)
    {
        var (employee, _) = await _self.ResolveAsync(cancellationToken);
        return new OvertimeReviewer(employee?.Id, _currentUser.HasPermission("overtime.manage"), _currentUser.HasPermission("overtime.approve"));
    }
}
