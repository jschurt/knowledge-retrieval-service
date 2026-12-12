using WO.RAG.KnowledgeRetrieval.Core.Models;

namespace WO.RAG.KnowledgeRetrieval.Core.Interfaces.Infrastructure;

/// <summary>
/// Splits the text of a single page into overlapping chunks, ready for embedding.
/// Works one page at a time so every chunk keeps an exact page number (chunks never
/// cross page boundaries). This is a capability the domain REQUIRES; implemented by the
/// embeddings infrastructure layer (e.g., using Microsoft.SemanticKernel.Text).
/// </summary>
public interface ITextChunker
{
    /// <summary>
    /// Splits a page's text into chunks.
    /// </summary>
    /// <param name="page">The page text to split (its page number is carried into every chunk).</param>
    /// <param name="maxTokens">Maximum tokens per chunk (upper bound of chunk size).</param>
    /// <param name="overlapTokens">Number of overlapping tokens between consecutive chunks.</param>
    /// <returns>The chunks of this page, in reading order.</returns>
    IReadOnlyList<TextChunk> Chunk(
        ExtractedText page,
        int maxTokens = 384,
        int overlapTokens = 50);
}
