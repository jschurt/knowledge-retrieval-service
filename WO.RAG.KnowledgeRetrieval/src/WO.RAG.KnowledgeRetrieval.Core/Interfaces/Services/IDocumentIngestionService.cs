using WO.RAG.KnowledgeRetrieval.Core.DTOs.Requests;
using WO.RAG.KnowledgeRetrieval.Core.DTOs.Responses;
using WO.RAG.KnowledgeRetrieval.Core.Results;

namespace WO.RAG.KnowledgeRetrieval.Core.Interfaces.Services;

/// <summary>
/// Ingests documents into the system. This is a capability the domain OFFERS to the API.
/// Internally it orchestrates the full pipeline (extract text, clean, chunk, embed, persist)
/// and applies business validation. Outcomes are returned as a Result: success carries an
/// IngestionResult; failure carries the errors (e.g., validation or "not found").
/// </summary>
public interface IDocumentIngestionService
{
    /// <summary>
    /// Ingests a new document: validates the input, processes the PDF, and stores it.
    /// If an identical document already exists (same content hash), it is not reprocessed
    /// and the result reflects a Duplicate outcome.
    /// </summary>
    /// <param name="content">The PDF content as a stream (not loaded fully into memory).</param>
    /// <param name="request">The document metadata provided by the caller.</param>
    /// <param name="cancellationToken">Token to cancel the (potentially long) operation.</param>
    /// <returns>Success with the IngestionResult, or failure with the errors.</returns>
    Task<Result<IngestionResult>> IngestAsync(
        Stream content,
        DocumentUploadRequest request,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Replaces the content of an existing document with a new version: removes the old chunks,
    /// reprocesses the new PDF, and updates the document. The document id is preserved.
    /// Fails with a NotFound error if no document with the given id exists.
    /// </summary>
    /// <param name="id">Id of the existing document to replace.</param>
    /// <param name="content">The new PDF content as a stream.</param>
    /// <param name="request">The updated document metadata.</param>
    /// <param name="cancellationToken">Token to cancel the operation.</param>
    /// <returns>Success with the IngestionResult (Updated), or failure with the errors.</returns>
    Task<Result<IngestionResult>> ReplaceAsync(
        Guid id,
        Stream content,
        DocumentUploadRequest request,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Indexes a document that was previously stored without indexing: reads the stored file,
    /// extracts and chunks its text, creates the embeddings and marks the document as Indexed.
    /// Idempotent: if the document is already indexed, nothing is done and no chunks are duplicated.
    /// Fails with NotFound if no document with the given id exists, and with a validation error
    /// if the file format cannot be indexed.
    /// </summary>
    /// <param name="id">Id of the stored document to index.</param>
    /// <param name="cancellationToken">Token to cancel the (potentially long) operation.</param>
    /// <returns>Success with the IngestionResult (Updated), or failure with the errors.</returns>
    Task<Result<IngestionResult>> IndexAsync(Guid id, CancellationToken cancellationToken = default);

    /// <summary>
    /// Removes a document from search without deleting it: deletes its chunks and marks it as
    /// NotIndexed. The stored file and the document record are kept, so it can still be downloaded.
    /// Idempotent: if the document is already not indexed, nothing is done.
    /// Fails with NotFound if no document with the given id exists.
    /// </summary>
    /// <param name="id">Id of the document to remove from search.</param>
    /// <param name="cancellationToken">Token to cancel the operation.</param>
    /// <returns>Success (no value), or failure with the errors.</returns>
    Task<Result> UnindexAsync(Guid id, CancellationToken cancellationToken = default);


}
