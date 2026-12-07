namespace Workora.Application.Features.Attendance.Common;

/// <summary>
/// Works out who is deciding an attendance correction.
/// </summary>
public interface ICorrectionReviewerResolver
{
    /// <summary>The signed-in user as a correction reviewer.</summary>
    Task<CorrectionReviewer> ResolveAsync(CancellationToken cancellationToken);
}
