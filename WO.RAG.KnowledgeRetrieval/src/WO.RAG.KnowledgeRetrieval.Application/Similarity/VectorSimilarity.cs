using System.Numerics.Tensors;
using WO.RAG.KnowledgeRetrieval.Core.Interfaces.Infrastructure;

namespace WO.RAG.KnowledgeRetrieval.Application.Similarity;

/// <summary>
/// Computes cosine similarity between embedding vectors and finds the top-K most similar candidates.
///
/// IMPORTANT: this implementation assumes all vectors are ALREADY L2-normalized (length 1). Under
/// that assumption, cosine similarity equals the dot product, which is what we compute (via
/// SIMD-accelerated TensorPrimitives.Dot). Our embedding generator produces normalized vectors, so
/// this holds. If you ever feed non-normalized vectors here, the scores will be WRONG (use a full
/// cosine that divides by the norms instead).
/// </summary>
public sealed class VectorSimilarity : IVectorSimilarity
{
    public float CalculateSimilarity(float[] a, float[] b)
    {
        if (a.Length != b.Length)
        {
            throw new ArgumentException(
                $"Vectors must have the same length to be compared (got {a.Length} and {b.Length}).");
        }

        // Dot product == cosine similarity BECAUSE the vectors are assumed L2-normalized (see summary).
        return TensorPrimitives.Dot(a, b);
    }

    public IReadOnlyList<(int Index, float Score)> FindMostSimilar(
        float[] query,
        IReadOnlyList<float[]> candidates,
        int topK)
    {
        // Phase 1: score every candidate against the query (brute force — we must score all to rank).
        var scored = new List<(int Index, float Score)>(candidates.Count);
        for (int i = 0; i < candidates.Count; i++)
        {
            float score = CalculateSimilarity(query, candidates[i]);
            scored.Add((i, score));
        }

        // Phase 2: sort by score (highest first) and take the top K.
        // Sorting all N is O(N log N); fine at our scale (thousands of chunks). If the corpus ever
        // grows to millions, switch to a partial-selection (heap) or a real vector index.
        return scored
            .OrderByDescending(pair => pair.Score)
            .Take(topK)
            .ToList();
    }

}
