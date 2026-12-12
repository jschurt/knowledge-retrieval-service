using Microsoft.Extensions.DependencyInjection;
using WO.RAG.KnowledgeRetrieval.Core.Interfaces.Infrastructure;

namespace WO.RAG.KnowledgeRetrieval.Infrastructure.Embeddings.Disabled.DependencyInjection;

/// <summary>
/// Registers the "indexing disabled" embeddings implementation. It is the alternative to
/// AddOnnxBertEmbeddings: exactly one of them is registered, chosen by the composition root. No model
/// is loaded and no embedding options are required.
/// </summary>
public static class DisabledEmbeddingsServiceCollectionExtensions
{
    public static IServiceCollection AddDisabledEmbeddings(this IServiceCollection services)
    {
        // Singleton, like the real generator: stateless and cheap.
        services.AddSingleton<IEmbeddingGenerator, DisabledEmbeddingGenerator>();

        return services;
    }
}
