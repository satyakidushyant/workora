namespace Workora.Application.Common.Interfaces;

/// <summary>
/// Exports a tenant's data (MultiTenancy_Architecture.md §9.3).
/// </summary>
public interface ITenantDataExporter
{
    /// <summary>
    /// Writes a ZIP archive with one CSV per tenant table plus <c>manifest.json</c>.
    /// Secrets (password hashes, refresh and reset tokens) are never exported; documents are listed with their file links.
    /// </summary>
    /// <param name="tenantId">The tenant id.</param>
    /// <param name="output">The stream the ZIP is written to.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>The number of rows exported per table.</returns>
    Task<IReadOnlyDictionary<string, int>> ExportAsync(int tenantId, Stream output, CancellationToken cancellationToken = default);
}
