using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using WO.RAG.KnowledgeRetrieval.Core.Interfaces.Infrastructure;

namespace WO.RAG.KnowledgeRetrieval.Infrastructure.Persistence.DependencyInjection;

/// <summary>
/// Registers the persistence layer (EF Core + SQLite): the DbContext, the repository, and the unit
/// of work. Kept in this project so the persistence layer owns its own DI wiring (the API just calls
/// AddPersistence). The connection string is read from configuration ("ConnectionStrings:Default").
/// </summary>
public static class PersistenceServiceCollectionExtensions
{
    public static IServiceCollection AddPersistence(this IServiceCollection services, IConfiguration configuration)
    {
        string connectionString = configuration.GetConnectionString("Default")
            ?? throw new InvalidOperationException("Missing connection string 'ConnectionStrings:Default'.");

        // AddDbContext registers AppDbContext as SCOPED (one per request) by default.
        services.AddDbContext<AppDbContext>(options => options.UseSqlite(connectionString));

        // Repository and Unit of Work share the SAME per-request DbContext instance (both scoped),
        // so what the repository stages is exactly what the unit of work commits.
        services.AddScoped<IDocumentRepository, DocumentRepository>();
        services.AddScoped<IUnitOfWork, UnitOfWork>();

        return services;
    }
}
                                                                                                                                                                    