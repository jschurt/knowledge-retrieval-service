namespace WO.RAG.KnowledgeRetrieval.Core.Interfaces.Infrastructure;

/// <summary>
/// Computes similarity between embedding vectors (cosine similarity).
/// A score near 1 means very similar in meaning; near 0 means unrelated.
/// This is a capability the domain REQUIRES; implemented by the embeddings layer
/// (e.g., using System.Numerics.Tensors / TensorPrimitives).
/// </summary>
public interface IVectorSimilarity
{
    /// <summary>
    /// Computes the cosine similarity between two vectors.
    /// Both vectors must have the same length.
    /// </summary>
    /// <returns>A score, typically between -1 and 1 (higher means more similar).</returns>
    float CalculateSimilarity(float[] a, float[] b);

    /// <summary>
    /// Compares a query vector against many candidate vectors and returns the top K matches,
    /// ordered from most to least similar.
    /// </summary>
    /// <param name="query">The query embedding.</param>
    /// <param name="candidates">The candidate embeddings (e.g., all chunk vectors).</param>
    /// <param name="topK">Maximum number of matches to return.</param>
    /// <returns>
    /// The best matches as (index, score) pairs, where index refers to the position in
    /// <paramref name="candidates"/>. The caller maps the index back to its chunk.
    /// </returns>
    IReadOnlyList<(int Index, float Score)> FindMostSimilar(
        float[] query,
        IReadOnlyList<float[]> candidates,
        int topK);
}
