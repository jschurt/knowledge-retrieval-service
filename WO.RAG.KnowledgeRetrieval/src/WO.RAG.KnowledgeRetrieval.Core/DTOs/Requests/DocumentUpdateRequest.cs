using WO.RAG.KnowledgeRetrieval.Core.Enums;

namespace WO.RAG.KnowledgeRetrieval.Core.DTOs.Requests;

/// <summary>
/// A PARTIAL update of a document's metadata (PATCH): only the fields that are present change. The file,
/// its name and its indexing state are never touched by this request.
/// </summary>
/// <param name="Description">
/// New description. Absent (null) = unchanged; an empty text = remove the description.
/// </param>
/// <param name="Type">New document type. Absent (null) = unchanged.</param>
/// <param name="VisibilityLabels">
/// The new, COMPLETE set of visibility labels (it replaces the current set; it is not additive).
/// Absent (null) = unchanged; an empty list = remove every label (the document becomes visible to everyone).
/// </param>
public record DocumentUpdateRequest(
    string? Description = null,
    DocumentType? Type = null,
    IReadOnlyList<string>? VisibilityLabels = null);
