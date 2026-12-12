using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using WO.RAG.KnowledgeRetrieval.Core.Interfaces.Infrastructure;
using WO.RAG.KnowledgeRetrieval.Infrastructure.Storage.FileSystem.Options;

namespace WO.RAG.KnowledgeRetrieval.Infrastructure.Storage.FileSystem.DependencyInjection;

/// <summary>
/// Registers the file-system storage: binds FileStorageOptions from configuration (with startup
/// validation) and registers IFileStorage. Kept here so the storage layer owns its own DI wiring.
/// </summary>
public static class StorageServiceCollectionExtensions
{
    public static IServiceCollection AddFileStorage(this IServiceCollection services, IConfiguration configuration)
    {
        // Bind the "FileStorage" config section to FileStorageOptions, and validate it at STARTUP:
        // if BasePath is missing/blank, the app fails fast on boot instead of on the first upload.
        services.AddOptions<FileStorageOptions>()
            .Bind(configuration.GetSection(FileStorageOptions.SectionName))
            .Validate(o => !string.IsNullOrWhiteSpace(o.BasePath), "FileStorage:BasePath is required.")
            .ValidateOnStart();

        // Stateless (holds only a read-only base path + logger; creates the dir once). Singleton is safe.
        services.AddSingleton<IFileStorage, FileStorage>();

        return services;
    }
}
