namespace Workora.Application.Features.Reports.Common;

/// <summary>Works out the signed-in <see cref="ReportActor"/>.</summary>
public interface IReportActorResolver
{
    /// <summary>The signed-in user.</summary>
    Task<ReportActor> ResolveAsync(CancellationToken cancellationToken);
}
