using WO.RAG.KnowledgeRetrieval.Core.Enums;

namespace WO.RAG.KnowledgeRetrieval.Core.DTOs.Responses;

/// <summary>
/// A single semantic search result: one relevant chunk of text with its similarity score
/// and the source document it came from. Shaped for API consumers — it exposes only what
/// they need (no internal fields like the vector blob).
/// </summary>
/// <param name="Score">Cosine similarity between the query and this chunk (higher = more relevant).</param>
/// <param name="Content">The chunk's text.</param>
/// <param name="PageNumber">The page in the source document where this text is located (traceability), or null for formats without pages.</param>
/// <param name="DocumentId">Id of the source document (for programmatic reference, e.g., file download).</param>
/// <param name="FileName">Name of the source document (for display).</param>
/// <param name="Type">Category of the source document (e.g., SOP, UserManual), for optional filtering/context.</param>
public record SearchResult(
    float Score,
    string Content,
    int? PageNumber,
    Guid DocumentId,
    string FileName,
    DocumentType Type);


