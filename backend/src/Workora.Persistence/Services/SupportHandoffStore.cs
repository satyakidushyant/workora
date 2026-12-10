using Microsoft.EntityFrameworkCore;
using Workora.Application.Common.Interfaces;
using Workora.Domain.Entities;

namespace Workora.Persistence.Services;

/// <summary>EF implementation of <see cref="ISupportHandoffStore"/>.</summary>
public sealed class SupportHandoffStore : ISupportHandoffStore
{
    private readonly AppDbContext _db;

    /// <summary>
    /// Initializes a new instance of the <see cref="SupportHandoffStore"/> class.
    /// </summary>
    public SupportHandoffStore(AppDbContext db)
    {
        _db = db;
    }

    /// <inheritdoc />
    public async Task AddAsync(SupportHandoff handoff, CancellationToken cancellationToken = default)
    {
        // Used and expired codes are never needed again.
        var stale = DateTimeOffset.UtcNow.AddDays(-1);
        await _db.SupportHandoffs.Where(h => h.ExpiresAt < stale).ExecuteDeleteAsync(cancellationToken);
        _db.SupportHandoffs.Add(handoff);
        await _db.SaveChangesAsync(cancellationToken);
    }

    /// <inheritdoc />
    public async Task<SupportHandoff?> RedeemAsync(string codeHash, DateTimeOffset now, CancellationToken cancellationToken = default)
    {
        var redeemed = await _db.SupportHandoffs
            .Where(h => h.CodeHash == codeHash && h.RedeemedAt == null && h.ExpiresAt >= now)
            .ExecuteUpdateAsync(s => s.SetProperty(h => h.RedeemedAt, now), cancellationToken);

        return redeemed == 1
            ? await _db.SupportHandoffs.AsNoTracking().SingleAsync(h => h.CodeHash == codeHash, cancellationToken)
            : null;
    }
}
