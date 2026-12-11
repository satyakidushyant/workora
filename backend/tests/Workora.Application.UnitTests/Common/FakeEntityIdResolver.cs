using Workora.Application.Common.Interfaces;
using Workora.Domain.Common;

namespace Workora.Application.UnitTests.Common;

/// <summary>
/// An <see cref="IEntityIdResolver"/> for tests: id <c>n</c> has the uuid <see cref="Uuid"/>(n) for every entity type, and any other
/// uuid (for example <see cref="Guid.NewGuid"/>) is unknown.
/// </summary>
public sealed class FakeEntityIdResolver : IEntityIdResolver
{
    /// <summary>The uuid the fake gives to id <paramref name="id"/>.</summary>
    /// <param name="id">The id.</param>
    /// <returns>The uuid.</returns>
    public static Guid Uuid(int id) => new(id, 0, 0, new byte[8]);

    /// <summary>The uuid the fake gives to id <paramref name="id"/>, or null.</summary>
    /// <param name="id">The id, or null.</param>
    /// <returns>The uuid, or null.</returns>
    public static Guid? Uuid(int? id) => id is int value ? Uuid(value) : null;

    /// <summary>The id of a uuid made by <see cref="Uuid(int)"/>, or null for any other uuid.</summary>
    /// <param name="uuid">The uuid.</param>
    /// <returns>The id, or null.</returns>
    public static int? Id(Guid uuid)
    {
        var bytes = uuid.ToByteArray();
        var id = BitConverter.ToInt32(bytes, 0);
        return id > 0 && bytes.Skip(4).All(b => b == 0) ? id : null;
    }

    /// <inheritdoc />
    public Task<int?> FindIdAsync<TEntity>(Guid uuid, CancellationToken cancellationToken = default) where TEntity : BaseEntity =>
        Task.FromResult(Id(uuid));

    /// <inheritdoc />
    public Task<IReadOnlyDictionary<Guid, int>> FindIdsAsync<TEntity>(IEnumerable<Guid> uuids, CancellationToken cancellationToken = default)
        where TEntity : BaseEntity =>
        Task.FromResult<IReadOnlyDictionary<Guid, int>>(uuids.Distinct().Where(u => Id(u).HasValue).ToDictionary(u => u, u => Id(u)!.Value));

    /// <inheritdoc />
    public Task<IReadOnlyDictionary<int, Guid>> FindUuidsAsync<TEntity>(IEnumerable<int> ids, CancellationToken cancellationToken = default)
        where TEntity : BaseEntity =>
        Task.FromResult<IReadOnlyDictionary<int, Guid>>(ids.Distinct().Where(i => i > 0).ToDictionary(i => i, Uuid));
}
