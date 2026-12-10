using Workora.Domain.Entities;

namespace Workora.Application.Common.Interfaces;

/// <summary>Keeps the one-time support hand-over codes (FR-AC.5).</summary>
public interface ISupportHandoffStore
{
    /// <summary>Saves a new code.</summary>
    Task AddAsync(SupportHandoff handoff, CancellationToken cancellationToken = default);

    /// <summary>
    /// Marks the code with <paramref name="codeHash"/> as used and returns it, in one atomic step, when it is unused and not
    /// expired at <paramref name="now"/>; otherwise returns null, so a code can never be used twice.
    /// </summary>
    Task<SupportHandoff?> RedeemAsync(string codeHash, DateTimeOffset now, CancellationToken cancellationToken = default);
}
