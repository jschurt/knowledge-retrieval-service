using WO.RAG.KnowledgeRetrieval.Core.DTOs.Requests;
using WO.RAG.KnowledgeRetrieval.Core.DTOs.Responses;
using WO.RAG.KnowledgeRetrieval.Core.Results;

namespace WO.RAG.KnowledgeRetrieval.Core.Interfaces.Services;

/// <summary>
/// Performs semantic search over the ingested documents. Validation of the request is done INSIDE
/// this use case (not left to the caller), so the domain is protected on every path: the outcome is
/// a Result — success carries the ranked matches; failure carries the validation errors.
/// </summary>
public interface IDocumentSearchService
{
    /// <summary>
    /// Searches for the chunks most semantically similar to the request's query, optionally filtered
    /// by document type, and restricted to the documents the caller may see. Validates the request
    /// first; on invalid input returns a failed Result.
    /// </summary>
    /// <param name="request">The search parameters (query, TopK, optional type filter).</param>
    /// <param name="allowedLabels">
    /// Visibility rule: null = no restriction (all indexed documents are searched); otherwise only
    /// documents without labels or sharing at least one label with this list (an empty list = only
    /// documents without labels). The filter is applied BEFORE ranking, so TopK counts only visible chunks.
    /// </param>
    /// <param name="cancellationToken">Token to cancel the operation.</param>
    /// <returns>
    /// Success with the top matches (ordered most-to-least relevant; may be empty), or failure with
    /// validation errors.
    /// </returns>
    Task<Result<IReadOnlyList<SearchResult>>> SearchAsync(
        SearchRequest request,
        IReadOnlyList<string>? allowedLabels,
        CancellationToken cancellationToken = default);
}
