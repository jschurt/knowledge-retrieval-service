using WO.RAG.KnowledgeRetrieval.Core.Interfaces.Infrastructure;

namespace WO.RAG.KnowledgeRetrieval.Infrastructure.Persistence;

/// <summary>
/// EF Core implementation of IUnitOfWork. Commits all changes staged through the repository
/// (adds/updates/removes) in a single transaction, by delegating to the DbContext's SaveChanges.
/// Shares the SAME AppDbContext instance as the repository (wired per-request in the API), so it
/// sees and commits exactly the changes the repository staged.
/// </summary>
public class UnitOfWork(AppDbContext _db) : IUnitOfWork
{
    public Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
        => _db.SaveChangesAsync(cancellationToken);
}