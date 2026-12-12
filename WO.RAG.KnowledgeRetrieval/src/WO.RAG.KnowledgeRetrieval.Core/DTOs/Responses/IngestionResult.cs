using WO.RAG.KnowledgeRetrieval.Core.Enums;

namespace WO.RAG.KnowledgeRetrieval.Core.DTOs.Responses;

/// <summary>
/// The outcome of a document ingestion, returned to the API caller.
/// Focuses on what the caller does not already know: the resulting document id, the status,
/// and processing figures (pages, chunk count). It intentionally does not echo back inputs
/// the caller already provided (type, description).
/// </summary>
/// <param name="Status">What happened: Created, Duplicate, or Updated.</param>
/// <param name="DocumentId">
/// Id of the resulting document. For Duplicate, this is the id of the pre-existing document.
/// </param>
/// <param name="FileName">The document's file name.</param>
/// <param name="TotalPages">
/// Number of pages in the source document (revealed by processing), or null for formats without
/// pages (e.g., TXT, Markdown, HTML).
/// </param>
/// <param name="ChunkCount">Number of chunks generated and stored for this document.</param>
public record IngestionResult(
    IngestionStatus Status,
    Guid DocumentId,
    string FileName,
    int? TotalPages,
    int ChunkCount);
