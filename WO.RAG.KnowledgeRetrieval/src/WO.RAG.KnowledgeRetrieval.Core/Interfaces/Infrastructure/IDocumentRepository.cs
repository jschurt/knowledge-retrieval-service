using WO.RAG.KnowledgeRetrieval.Core.Entities;
using WO.RAG.KnowledgeRetrieval.Core.Enums;

namespace WO.RAG.KnowledgeRetrieval.Core.Interfaces.Infrastructure;

/// <summary>
/// Persists and queries documents and their chunks. Abstracts away the storage technology
/// (implemented with EF Core + SQLite in the persistence layer).
/// Write methods (Add/Update/Delete) only STAGE changes in memory; nothing is persisted
/// until IUnitOfWork.SaveChangesAsync is called. That is why they are synchronous and return
/// void — they perform no I/O. Read methods hit the database immediately, so they are async.
/// This is a capability the domain REQUIRES.
/// </summary>
public interface IDocumentRepository
{
    // ---- Reads (hit the database now → async) ----

    // ---- Reads for END USERS: the visibility rule applies (see GetByIdAsync) ----

    /// <summary>
    /// Gets a document by id (with its labels), or null if it does not exist OR is not visible to the
    /// caller. See <paramref name="allowedLabels"/> for the visibility rule.
    /// </summary>
    /// <param name="allowedLabels">
    /// The visibility rule, shared by every read method of this repository:
    /// null = no restriction (the caller sees everything);
    /// otherwise only documents WITHOUT labels, or sharing at least one label with this list
    /// (an empty list therefore means "only documents without labels"). Labels are normalized by the
    /// implementation. This is a convenience filter, not a security barrier.
    /// </param>
    /// <param name="id">Id of the document.</param>
    /// <param name="cancellationToken">Token to cancel the operation.</param>
    Task<Document?> GetByIdAsync(
        Guid id,
        IReadOnlyList<string>? allowedLabels,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Lists documents with metadata and labels only (never loads chunks/vectors), restricted by the
    /// visibility rule (see <see cref="GetByIdAsync"/>). Safe for the listing endpoint.
    /// </summary>
    Task<IReadOnlyList<Document>> GetAllAsync(
        IReadOnlyList<string>? allowedLabels,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Loads chunks (with their vector blobs) for semantic search, restricted by the visibility rule
    /// (see <see cref="GetByIdAsync"/>), by embedding model and optionally by document type.
    /// Only chunks of documents indexed with the given embedding model are returned: vectors from a
    /// different model are not comparable with the query vector and would produce wrong rankings.
    /// WARNING: this can be large; it is intended specifically for the brute-force similarity search.
    /// </summary>
    Task<IReadOnlyList<DocumentChunk>> GetChunksForSearchAsync(
        string embeddingModelId,
        IReadOnlyList<string>? allowedLabels,
        IReadOnlyList<DocumentType>? documentTypes = null,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets a document by its id INCLUDING its chunks. Unlike GetByIdAsync (metadata only), this
    /// loads the chunk collection — needed when the chunks must be tracked for modification/removal
    /// (e.g., replacing a document's content). Use sparingly: chunks carry heavy vectors.
    /// </summary>
    Task<Document?> GetByIdWithChunksAsync(Guid id, CancellationToken cancellationToken = default);


    // ---- Management and internal operations: NOT filtered by visibility. They work with the real state
    // (duplicate detection, replace, index, un-index), so a hidden document must still be found. ----

    /// <summary>
    /// Gets a document by its SHA-256 file hash, or null if none exists.
    /// Used during upload to detect duplicate content (same bytes already ingested).
    /// </summary>
    Task<Document?> GetByFileHashAsync(string fileHash, CancellationToken cancellationToken = default);


    /// <summary>
    /// Counts documents marked as indexed whose vectors were produced by a model other than the given
    /// one. Those documents are excluded from search until they are re-indexed (un-index, then index).
    /// </summary>
    Task<int> CountIndexedWithOtherModelAsync(
        string embeddingModelId,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Counts how many chunks belong to the given document, without loading the chunks themselves.
    /// Used to report chunk counts (e.g., in ingestion results) efficiently.
    /// </summary>
    Task<int> GetChunksCountAsync(Guid documentId, CancellationToken cancellationToken = default);


    // ---- Writes (only stage changes → synchronous, committed via IUnitOfWork) ----

    /// <summary>
    /// Stages a new document (with its chunks) for insertion.
    /// </summary>
    void Add(Document document);

    /// <summary>
    /// Stages updates to an existing document. The document's id is preserved.
    /// Replacing chunks (removing old ones, adding new ones) is coordinated by the service layer.
    /// </summary>
    void Update(Document document);

    /// <summary>
    /// Stages a document for deletion. Its chunks are removed as well (cascade delete).
    /// Note: removing the physical PDF file from disk is handled by the service layer,
    /// not by the repository (which only owns the database).
    /// </summary>
    void Delete(Document document);

    /// <summary>
    /// Stages the given chunks for removal. Like the other write methods, this only marks them;
    /// the deletion is committed by IUnitOfWork.SaveChangesAsync (part of the same transaction).
    /// </summary>
    void RemoveChunks(IEnumerable<DocumentChunk> chunks);

}
