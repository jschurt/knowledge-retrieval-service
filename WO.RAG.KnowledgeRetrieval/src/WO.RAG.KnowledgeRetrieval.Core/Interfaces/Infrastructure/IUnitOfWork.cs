namespace WO.RAG.KnowledgeRetrieval.Core.Interfaces.Infrastructure;

/// <summary>
/// Represents a unit of work: a set of changes prepared through repositories that are
/// committed together in a single database transaction. Repositories only stage changes
/// (Add/Update/Delete in memory); calling SaveChangesAsync commits them atomically —
/// either all changes are persisted, or none are.
/// Implemented by the persistence layer (the EF Core DbContext is itself a unit of work).
/// </summary>
public interface IUnitOfWork
{
    /// <summary>
    /// Commits all staged changes to the database in one transaction.
    /// </summary>
    /// <returns>The number of state entries written to the database.</returns>
    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
