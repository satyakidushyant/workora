namespace Workora.Domain.Interfaces;

/// <summary>
/// Represents a Unit of Work for managing database transactions and saves.
/// </summary>
public interface IUnitOfWork
{
    /// <summary>
    /// Saves all changes made in this context to the database.
    /// </summary>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>The number of state entries written to the database.</returns>
    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Opens a database transaction if none is open. Used by checks that lock rows (for example the seat cap);
    /// the command pipeline commits it after the final save, or rolls it back on an exception.
    /// </summary>
    Task EnsureTransactionAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;

    /// <summary>Commits the open transaction, if any.</summary>
    Task CommitTransactionAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;

    /// <summary>Rolls back the open transaction, if any.</summary>
    Task RollbackTransactionAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;

    /// <summary>
    /// Saves <paramref name="entity"/> only if it is still at <paramref name="version"/>, the version the caller loaded
    /// (NFR-CONC.1). Null skips the check, for callers that do not send a version.
    /// </summary>
    void ExpectVersion<TEntity>(TEntity entity, uint? version) where TEntity : class
    {
    }
}
