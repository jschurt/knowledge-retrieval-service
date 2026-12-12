namespace WO.RAG.KnowledgeRetrieval.Core.Enums;

/// <summary>
/// Whether a document's content has been indexed for semantic search.
/// A document can always be stored and downloaded; indexing (extract, chunk, embed) is optional.
///
/// IMPORTANT: numeric values are assigned explicitly. The status is persisted as its NAME (text),
/// so adding new members later is safe; never rename or reuse an existing member.
/// </summary>
public enum IndexingStatus
{
    /// <summary>Stored only: no chunks exist and the document never appears in search results.</summary>
    NotIndexed = 0,

    /// <summary>Indexed: its chunks and embeddings exist and the document is searchable.</summary>
    Indexed = 1,
}
