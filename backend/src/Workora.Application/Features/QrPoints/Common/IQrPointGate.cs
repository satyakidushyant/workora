using Workora.Domain.Entities;

namespace Workora.Application.Features.QrPoints.Common;

/// <summary>Lets a gate screen in by its display key and scopes the request to the point's organization and company (FR-17.6).</summary>
public interface IQrPointGate
{
    /// <summary>The point the key belongs to, with the request now scoped to its company; or the reason it is refused.</summary>
    /// <param name="key">The display key from the header.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The point and its company's name, or the error.</returns>
    Task<(QrPoint? Point, string? CompanyName, string? Error)> OpenAsync(string? key, CancellationToken cancellationToken = default);
}
