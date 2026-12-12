namespace WO.RAG.KnowledgeRetrieval.Core.Enums;

/// <summary>
/// Describes the outcome of a document ingestion, so the caller knows what actually happened.
/// </summary>
public enum IngestionStatus
{
    /// <summary>A new document was processed and stored.</summary>
    Created = 0,

    /// <summary>
    /// An identical document already existed (same file hash), so it was not reprocessed;
    /// the existing document is returned instead.
    /// </summary>
    Duplicate = 1,

    /// <summary>An existing document's content was replaced with a new version.</summary>
    Updated = 2,
}
