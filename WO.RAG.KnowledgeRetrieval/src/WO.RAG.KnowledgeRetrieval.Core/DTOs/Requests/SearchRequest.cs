using WO.RAG.KnowledgeRetrieval.Core.Enums;

namespace WO.RAG.KnowledgeRetrieval.Core.DTOs.Requests;

/// <summary>
/// The request body for a semantic search. Mirrors the parameters of IDocumentSearchService.SearchAsync
/// as a single explicit contract, so the API surface is documented and easy to extend.
/// </summary>
/// <param name="Query">The user's search text.</param>
/// <param name="TopK">Maximum number of results to return, ordered by relevance (highest first). Defaults to 5.</param>
/// <param name="DocumentTypes">
/// Optional filter: restrict the search to documents of these types. When null or empty, all documents
/// are searched.
/// </param>
public record SearchRequest(
    string Query,
    int TopK = 5,
    IReadOnlyList<DocumentType>? DocumentTypes = null);
