namespace WO.RAG.KnowledgeRetrieval.Core.Interfaces.Infrastructure;

/// <summary>
/// Turns text into embedding vectors (float arrays) for semantic search.
/// The two methods express INTENT — indexing (content to be stored and found) vs
/// searching (a query used to find content) — because some models require a different
/// treatment for each (e.g., the E5 model prefixes "passage: " vs "query: ").
/// That model-specific detail is encapsulated here and never leaks to callers.
/// This is a capability the domain REQUIRES; implemented by the embeddings layer
/// (e.g., using ONNX Runtime running multilingual-e5-small).
/// </summary>
public interface IEmbeddingGenerator
{
    /// <summary>
    /// Stable identifier of the model (and variant) that produces the vectors, e.g.
    /// "bge-small-en-v1.5-int8". Vectors from different model ids are NOT comparable, so this id is
    /// stored with each indexed document and used to keep incompatible vectors out of search.
    /// </summary>
    string ModelId { get; }

    /// <summary>
    /// Generates embeddings for content that will be indexed (stored for later retrieval).
    /// Processes a batch, since ingestion produces many chunks and batching is far more
    /// efficient than one-by-one inference.
    /// </summary>
    /// <param name="texts">The clean chunk texts to embed (without any model-specific prefix).</param>
    /// <param name="cancellationToken">Token to cancel the (potentially heavy) operation.</param>
    /// <returns>One vector per input text, in the same order as the input.</returns>
    Task<IReadOnlyList<float[]>> GenerateForIndexingAsync(
        IReadOnlyList<string> texts,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Generates the embedding for a single search query.
    /// </summary>
    /// <param name="query">The user's search text (without any model-specific prefix).</param>
    /// <param name="cancellationToken">Token to cancel the operation.</param>
    /// <returns>The query's embedding vector.</returns>
    Task<float[]> GenerateForSearchAsync(
        string query,
        CancellationToken cancellationToken = default);
}
