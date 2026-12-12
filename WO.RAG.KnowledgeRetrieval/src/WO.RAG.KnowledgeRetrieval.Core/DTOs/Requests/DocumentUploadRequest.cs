using WO.RAG.KnowledgeRetrieval.Core.Enums;

namespace WO.RAG.KnowledgeRetrieval.Core.DTOs.Requests;

/// <summary>
/// The metadata a caller provides when uploading a document. The PDF content itself is passed
/// separately as a Stream (a stream is a managed resource, not a plain data value, so it does
/// not belong inside this record).
/// </summary>
/// <param name="FileName">Original name of the uploaded file (e.g., "product-manual.pdf").</param>
/// <param name="Type">Category chosen by the caller for this document.</param>
/// <param name="Description">Optional free-text description of the document (null if not provided).</param>
/// <param name="IndexDocumentForSearch">When true, the content is extracted and indexed for semantic search; when false, the document is only stored (downloadable, but never returned by search).</param>
/// <param name="VisibilityLabels">
/// Optional visibility labels for the document (opaque text defined by the client application). On upload,
/// null or empty means no labels (visible to everyone). On replace, null keeps the current labels and a list
/// (even an empty one) sets them.
/// </param>
public record DocumentUploadRequest(
    string FileName,
    DocumentType Type,
    string? Description,
    bool IndexDocumentForSearch = false,
    IReadOnlyList<string>? VisibilityLabels = null);
