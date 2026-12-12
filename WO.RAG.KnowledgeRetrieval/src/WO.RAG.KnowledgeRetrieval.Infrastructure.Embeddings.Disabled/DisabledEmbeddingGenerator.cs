using WO.RAG.KnowledgeRetrieval.Core.Interfaces.Infrastructure;

namespace WO.RAG.KnowledgeRetrieval.Infrastructure.Embeddings.Disabled;

/// <summary>
/// Stand-in for the embedding generator when indexing is disabled. It exists so the services that
/// require an IEmbeddingGenerator can still be built, without loading any embedding model. It is a
/// safety net, not a mock: callers are expected to check that indexing is enabled first (and return a
/// clear error), so reaching these methods indicates a bug.
/// </summary>
public sealed class DisabledEmbeddingGenerator : IEmbeddingGenerator
{
    private const string DisabledMessage = "Indexing is disabled. This operation is not available.";

    /// <summary>There is no model while indexing is disabled; this value never matches a real model id.</summary>
    public string ModelId => "none";

    public Task<IReadOnlyList<float[]>> GenerateForIndexingAsync(
        IReadOnlyList<string> texts,
        CancellationToken cancellationToken = default)
        => throw new InvalidOperationException(DisabledMessage);

    public Task<float[]> GenerateForSearchAsync(
        string query,
        CancellationToken cancellationToken = default)
        => throw new InvalidOperationException(DisabledMessage);
}
