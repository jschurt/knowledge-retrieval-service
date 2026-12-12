namespace WO.RAG.KnowledgeRetrieval.Api.Options;

/// <summary>
/// Service-wide switch for the indexing capability (extract, chunk, embed, semantic search).
/// When disabled, the embedding model is not loaded, uploads can only store documents, and
/// indexing and search are unavailable. Storing, listing, downloading and deleting keep working.
/// </summary>
public class IndexingOptions
{
    public const string SectionName = "Indexing";

    public bool? Enabled { get; set; }

}
