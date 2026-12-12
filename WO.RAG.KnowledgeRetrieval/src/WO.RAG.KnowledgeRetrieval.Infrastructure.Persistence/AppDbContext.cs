using Microsoft.EntityFrameworkCore;
using WO.RAG.KnowledgeRetrieval.Core.Entities;

namespace WO.RAG.KnowledgeRetrieval.Infrastructure.Persistence;

/// <summary>
/// The EF Core database context: the session with the database and the map of its tables.
/// It also acts as the Unit of Work — changes to tracked entities are committed atomically by
/// SaveChanges. The concrete provider/connection (e.g., SQLite + file path) is supplied via
/// options by the composition root (the API), keeping this context provider-agnostic.
/// </summary>
public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    /// <summary>The documents table.</summary>
    public DbSet<Document> Documents => Set<Document>();

    /// <summary>The document chunks table.</summary>
    public DbSet<DocumentChunk> DocumentChunks => Set<DocumentChunk>();

    /// <summary>
    /// Applies all IEntityTypeConfiguration classes found in this assembly (DocumentConfiguration,
    /// DocumentChunkConfiguration, ...). New configuration classes are picked up automatically.
    /// </summary>
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);
        base.OnModelCreating(modelBuilder);
    }

}
