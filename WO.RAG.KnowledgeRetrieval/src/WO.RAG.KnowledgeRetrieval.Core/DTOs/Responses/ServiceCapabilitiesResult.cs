namespace WO.RAG.KnowledgeRetrieval.Core.DTOs.Responses;

/// <summary>
/// Describes which optional capabilities this service instance currently offers, so clients can
/// adapt their UI (for example, hide indexing options when indexing is disabled).
/// </summary>
/// <param name="IndexingEnabled">
/// True when documents can be indexed and searched semantically. When false, documents can only be
/// stored, listed, downloaded and deleted.
/// </param>
public record ServiceCapabilitiesResult(bool IndexingEnabled);
