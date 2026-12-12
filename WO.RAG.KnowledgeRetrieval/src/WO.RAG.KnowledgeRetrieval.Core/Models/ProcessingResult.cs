namespace WO.RAG.KnowledgeRetrieval.Core.Models;

/// <summary>
/// The result of processing a document through the full pipeline (extract -> clean -> chunk ->
/// embed): the processed chunks (text + page + embedding) plus the document's total page count.
/// This is what the ingestion service uses to build the Document and its chunks.
/// </summary>
/// <param name="Chunks">The processed chunks, ready to become DocumentChunk entities.</param>
/// <param name="TotalPages">
/// The total number of pages in the source document, or null for formats without pages.
/// Carried through from extraction.
/// </param>
/// <param name="EmbeddingModelId">
/// Id of the embedding model that produced the chunks' vectors. It travels with the vectors so the
/// document can record which model they belong to (see IEmbeddingGenerator.ModelId).
/// </param>
public record ProcessingResult(
    IReadOnlyList<ProcessedChunk> Chunks,
    int? TotalPages,
    string EmbeddingModelId);
