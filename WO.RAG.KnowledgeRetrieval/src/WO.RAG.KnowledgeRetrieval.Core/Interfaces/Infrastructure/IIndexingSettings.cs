namespace WO.RAG.KnowledgeRetrieval.Core.Interfaces.Infrastructure;

/// <summary>
/// Tells the application whether the indexing capability (extract, chunk, embed, semantic search)
/// is enabled for this service instance. It is a capability the domain REQUIRES; the API implements it
/// from configuration, so the application layer never reads configuration itself.
/// </summary>
public interface IIndexingSettings
{
    /// <summary>True when documents can be indexed and searched; false when they can only be stored.</summary>
    bool IsEnabled { get; }
}
