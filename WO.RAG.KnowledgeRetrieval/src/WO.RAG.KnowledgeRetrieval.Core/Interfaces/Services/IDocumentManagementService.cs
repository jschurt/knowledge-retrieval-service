using WO.RAG.KnowledgeRetrieval.Core.DTOs.Requests;
using WO.RAG.KnowledgeRetrieval.Core.DTOs.Responses;
using WO.RAG.KnowledgeRetrieval.Core.Results;

namespace WO.RAG.KnowledgeRetrieval.Core.Interfaces.Services;

/// <summary>
/// Manages EXISTING documents: listing, fetching details, downloading the file, and deleting.
/// This is the "lightweight" counterpart to ingestion/search — it never reprocesses content.
/// Grouped into one service because these operations share the same dependencies (repository,
/// file storage, unit of work) and change together. A capability the domain OFFERS to the API.
/// </summary>
public interface IDocumentManagementService
{
    /// <summary>
    /// Lists the documents the caller may see, as lightweight summaries (metadata and labels only, never
    /// chunks/vectors). An empty list is a valid result, not an error, so there is no Result wrapper.
    /// </summary>
    /// <param name="allowedLabels">
    /// Visibility rule: null = no restriction (everything is listed); otherwise only documents without
    /// labels or sharing at least one label with this list (an empty list = only documents without labels).
    /// </param>
    /// <param name="cancellationToken">Token to cancel the operation.</param>
    Task<IReadOnlyList<DocumentSummary>> ListAsync(
        IReadOnlyList<string>? allowedLabels,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets a single document's summary by id. Fails with a NotFound error if the document does not exist
    /// OR is not visible to the caller (the same answer, so a hidden document is not revealed).
    /// </summary>
    /// <param name="id">Id of the document.</param>
    /// <param name="allowedLabels">Visibility rule (see ListAsync).</param>
    /// <param name="cancellationToken">Token to cancel the operation.</param>
    Task<Result<DocumentSummary>> GetByIdAsync(
        Guid id,
        IReadOnlyList<string>? allowedLabels,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Opens the document's physical file for download: returns its content stream plus the metadata the
    /// HTTP layer needs (file name). Fails with a NotFound error if the document does not exist, is not
    /// visible to the caller, or its file is missing. OWNERSHIP: the returned stream is owned by the caller,
    /// who disposes it (see DocumentFileResult).
    /// </summary>
    /// <param name="id">Id of the document.</param>
    /// <param name="allowedLabels">Visibility rule (see ListAsync).</param>
    /// <param name="cancellationToken">Token to cancel the operation.</param>
    Task<Result<DocumentFileResult>> GetFileAsync(
        Guid id,
        IReadOnlyList<string>? allowedLabels,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Deletes a document: removes it (and its chunks, via cascade) from the database AND removes the
    /// physical file from storage. Fails with a NotFound error if no document with the given id exists.
    /// Returns a Result with no value on success (the endpoint maps it to 204 No Content).
    /// </summary>
    Task<Result> DeleteAsync(Guid id, CancellationToken cancellationToken = default);

    /// <summary>
    /// Changes a document's metadata (description, type, visibility labels) WITHOUT touching its file,
    /// name or indexing state. Only the fields present in the request change; the labels, when present,
    /// replace the whole current set. Validates the request first. This is a management operation, so the
    /// visibility filter is not applied. Fails with NotFound if the document does not exist and with a
    /// validation error on invalid input; on success returns the updated summary.
    /// </summary>
    /// <param name="id">Id of the document to update.</param>
    /// <param name="request">The fields to change (absent fields are left as they are).</param>
    /// <param name="cancellationToken">Token to cancel the operation.</param>
    Task<Result<DocumentSummary>> UpdateAsync(
        Guid id,
        DocumentUpdateRequest request,
        CancellationToken cancellationToken = default);
}
