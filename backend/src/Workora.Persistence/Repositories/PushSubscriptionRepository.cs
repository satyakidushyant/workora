using Microsoft.EntityFrameworkCore;
using Workora.Domain.Entities;
using Workora.Domain.Interfaces;

namespace Workora.Persistence.Repositories;

/// <inheritdoc cref="IPushSubscriptionRepository"/>
public class PushSubscriptionRepository : GenericRepository<PushSubscription>, IPushSubscriptionRepository
{
    public PushSubscriptionRepository(AppDbContext dbContext) : base(dbContext) { }

    /// <inheritdoc />
    public async Task<List<PushSubscription>> ListForUserAsync(int userId, CancellationToken cancellationToken = default) =>
        await _dbContext.Set<PushSubscription>().Where(p => p.UserId == userId)
            .OrderByDescending(p => p.SubscribedAt).ThenByDescending(p => p.Id).ToListAsync(cancellationToken);

    /// <inheritdoc />
    public async Task<List<PushSubscription>> GetByEndpointAsync(string endpoint, CancellationToken cancellationToken = default) =>
        await _dbContext.Set<PushSubscription>().Where(p => p.Endpoint == endpoint).ToListAsync(cancellationToken);

    /// <inheritdoc />
    public async Task<List<PushSubscription>> ForUsersAsync(IReadOnlyCollection<int> userIds, CancellationToken cancellationToken = default) =>
        userIds.Count == 0 ? new List<PushSubscription>()
            : await _dbContext.Set<PushSubscription>().Where(p => userIds.Contains(p.UserId)).AsNoTracking().ToListAsync(cancellationToken);

    /// <inheritdoc />
    public async Task<int> DeleteAsync(IReadOnlyCollection<int> ids, CancellationToken cancellationToken = default) =>
        ids.Count == 0 ? 0 : await _dbContext.Set<PushSubscription>().Where(p => ids.Contains(p.Id)).ExecuteDeleteAsync(cancellationToken);
}
