using Workora.Domain.Entities;

namespace Workora.Domain.Interfaces;

/// <summary>The devices people get push notifications on (FR-37.2).</summary>
public interface IPushSubscriptionRepository : IRepository<PushSubscription>
{
    /// <summary>A person's devices, newest first.</summary>
    Task<List<PushSubscription>> ListForUserAsync(int userId, CancellationToken cancellationToken = default);

    /// <summary>The rows with this push address, tracked (one per person who turned push on in that browser).</summary>
    Task<List<PushSubscription>> GetByEndpointAsync(string endpoint, CancellationToken cancellationToken = default);

    /// <summary>The devices of these people, not tracked.</summary>
    Task<List<PushSubscription>> ForUsersAsync(IReadOnlyCollection<int> userIds, CancellationToken cancellationToken = default);

    /// <summary>Deletes these devices.</summary>
    Task<int> DeleteAsync(IReadOnlyCollection<int> ids, CancellationToken cancellationToken = default);
}
