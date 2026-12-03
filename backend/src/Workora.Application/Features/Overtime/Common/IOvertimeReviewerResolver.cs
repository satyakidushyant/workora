using MediatR;

namespace Workora.Application.Features.Overtime.Common;

/// <summary>Works out the signed-in user as an overtime reviewer.</summary>
public interface IOvertimeReviewerResolver
{
    /// <summary>The signed-in user as a reviewer.</summary>
    Task<OvertimeReviewer> ResolveAsync(CancellationToken cancellationToken);
}
