using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace WO.RAG.KnowledgeRetrieval.Infrastructure.Persistence;

/// <summary>
/// Design-time factory used ONLY by the `dotnet ef` tools (migrations add / database update) to
/// construct an AppDbContext when the application is NOT running. At runtime the context is created
/// by DI (see AddPersistence); this factory is never used then. It exists because the context lives
/// in a class library with no startup of its own, so the tools need to be told how to build it.
/// </summary>
public sealed class AppDbContextFactory : IDesignTimeDbContextFactory<AppDbContext>
{
    public AppDbContext CreateDbContext(string[] args)
    {
        // A fixed, design-time connection string. This DB file is only used by the tools (to create
        // migrations and, if run here, a local dev DB). The RUNTIME connection string still comes
        // from appsettings via AddPersistence — this value does not affect the running app.
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlite("Data Source=knowledge-retrieval.db")
            .Options;

        return new AppDbContext(options);
    }
}
