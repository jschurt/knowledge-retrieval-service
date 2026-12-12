using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using WO.RAG.KnowledgeRetrieval.Core.Interfaces.Infrastructure;
using WO.RAG.KnowledgeRetrieval.Infrastructure.Embeddings.Onnx.Bert.Options;

namespace WO.RAG.KnowledgeRetrieval.Infrastructure.Embeddings.Onnx.Bert.DependencyInjection;

/// <summary>
/// Registers the ONNX/BERT embeddings layer: binds EmbeddingOptions from configuration (with startup
/// validation) and registers the embedding generator. The generator
/// is a MANDATORY singleton (it loads the ONNX model + tokenizer once into native memory and is
/// thread-safe). Kept here so this implementation project owns its own DI wiring.
/// </summary>
public static class EmbeddingsServiceCollectionExtensions
{
    public static IServiceCollection AddOnnxBertEmbeddings(this IServiceCollection services, IConfiguration configuration)
    {
        // Bind "Embedding" and validate at STARTUP: model/vocab paths must be set, or the app fails
        // fast on boot (they default to empty precisely to force explicit configuration).
        services.AddOptions<EmbeddingOptions>()
            .Bind(configuration.GetSection(EmbeddingOptions.SectionName))
            .Validate(o => !string.IsNullOrWhiteSpace(o.ModelPath), "Embedding:ModelPath is required.")
            .Validate(o => !string.IsNullOrWhiteSpace(o.VocabPath), "Embedding:VocabPath is required.")
            .Validate(o => !string.IsNullOrWhiteSpace(o.ModelId), "Embedding:ModelId is required.")
            .ValidateOnStart();

        // Singleton: loads the ONNX model + tokenizer once (expensive, native, thread-safe Run()).
        // The container disposes it at shutdown (it implements IDisposable).
        services.AddSingleton<IEmbeddingGenerator, OnnxEmbeddingGenerator>();

        return services;
    }
}
