using WO.RAG.KnowledgeRetrieval.Core.Enums;

namespace WO.RAG.KnowledgeRetrieval.Core.DTOs.Responses;

/// <summary>
/// A read-only projection of a Document, shaped for listing and detail endpoints.
/// It exposes only client-facing metadata — it deliberately omits internal fields
/// (FileHash, StoragePath) and the heavy Chunks collection, so it is safe and cheap
/// to serialize.
/// </summary>
/// <param name="Id">Unique identifier of the document (use it for GET/{id}, delete, and file download).</param>
/// <param name="FileName">Original name of the uploaded file (e.g., "product-manual.pdf").</param>
/// <param name="Type">Category of the document (e.g., UserManual, SOP, Policy).</param>
/// <param name="Description">Optional free-text description provided by the user, or null if none.</param>
/// <param name="TotalPages">Total number of pages, or null for formats without pages (TXT, Markdown, HTML).</param>
/// <param name="FileSizeBytes">Size of the file in bytes.</param>
/// <param name="IndexingStatus">Whether the document is indexed for semantic search (Indexed) or only stored (NotIndexed). Only Indexed documents appear in search results.</param>
/// <param name="VisibilityLabels">Visibility labels of the document (sorted). Empty means the document is visible to everyone.</param>
/// <param name="UploadedAt">When the document was ingested (DateTimeOffset in UTC; the client converts to the user's local time for display).</param>
public record DocumentSummary(
    Guid Id,
    string FileName,
    DocumentType Type,
    string? Description,
    int? TotalPages,
    long FileSizeBytes,
    IndexingStatus IndexingStatus,
    IReadOnlyList<string> VisibilityLabels,
    DateTimeOffset UploadedAt);
