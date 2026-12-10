using Workora.Application.Features.SuperAdmin.DTOs;

namespace Workora.Application.Common.Interfaces;

/// <summary>Reads the platform-wide figures for the admin dashboard, across every organization.</summary>
public interface IPlatformMetricsReader
{
    /// <summary>Reads the figures; failures in the last <paramref name="failedSince"/> are counted.</summary>
    Task<PlatformMetricsData> ReadAsync(DateTimeOffset failedSince, CancellationToken cancellationToken = default);
}
