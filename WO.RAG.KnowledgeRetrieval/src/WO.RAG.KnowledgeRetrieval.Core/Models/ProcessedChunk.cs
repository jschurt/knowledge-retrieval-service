namespace WO.RAG.KnowledgeRetrieval.Core.Models;

/// <summary>
/// A fully processed chunk: a TextChunk (its clean text and originating page) together with the
/// embedding vector computed for that text. Composed of a TextChunk rather than repeating its
/// fields, making the relationship explicit: a processed chunk is a text chunk plus its embedding.
/// Has no Id or DocumentId yet; those are set when the parent Document is created.
/// </summary>
/// <param name="Chunk">The text chunk (content and page) this embedding was computed from.</param>
/// <param name="Embedding">The embedding vector computed for the chunk's content.</param>
public record ProcessedChunk(
    TextChunk Chunk,
    float[] Embedding);
