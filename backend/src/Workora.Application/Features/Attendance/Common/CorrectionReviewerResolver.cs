using Workora.Application.Common;
using Workora.Application.Common.Interfaces;
using Workora.Shared.Constants.Authorization;

namespace Workora.Application.Features.Attendance.Common;

/// <summary>
/// Reads the signed-in user's employee record and attendance permissions.
/// </summary>
public sealed class CorrectionReviewerResolver : ICorrectionReviewerResolver
{
    private readonly ISelfServiceEmployeeResolver _self;
    private readonly ICurrentUserService _currentUser;

    /// <summary>
    /// Initializes a new instance of the <see cref="CorrectionReviewerResolver"/> class.
    /// </summary>
    public CorrectionReviewerResolver(ISelfServiceEmployeeResolver self, ICurrentUserService currentUser)
    {
        _self = self;
        _currentUser = currentUser;
    }

    /// <inheritdoc />
    public async Task<CorrectionReviewer> ResolveAsync(CancellationToken cancellationToken)
    {
        var (employee, _) = await _self.ResolveAsync(cancellationToken);
        return new CorrectionReviewer(
            employee?.Id,
            _currentUser.HasPermission(PolicyNames.Attendance.Manage),
            _currentUser.HasPermission(PolicyNames.Attendance.Approve));
    }
}
