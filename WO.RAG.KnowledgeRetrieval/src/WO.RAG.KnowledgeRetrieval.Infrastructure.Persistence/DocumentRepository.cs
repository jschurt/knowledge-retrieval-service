using Microsoft.EntityFrameworkCore;
using WO.RAG.KnowledgeRetrieval.Core.Entities;
using WO.RAG.KnowledgeRetrieval.Core.Enums;
using WO.RAG.KnowledgeRetrieval.Core.Interfaces.Infrastructure;
using WO.RAG.KnowledgeRetrieval.Infrastructure.Persistence.Extensions;

namespace WO.RAG.KnowledgeRetrieval.Infrastructure.Persistence;

/// <summary>
/// EF Core implementation of IDocumentRepository over the AppDbContext. Read methods query the
/// database immediately; write methods only stage changes (the commit is done by IUnitOfWork,
/// which shares the same DbContext).
/// </summary>
public class DocumentRepository(AppDbContext _db) : IDocumentRepository
{
    // ---- Reads ----

    public async Task<Document?> GetByIdAsync(
        Guid id,
        IReadOnlyList<string>? allowedLabels,
        CancellationToken cancellationToken = default)
        => await _db.Documents
            .Include(d => d.Labels)
            .WhereVisibleTo(allowedLabels)
            .FirstOrDefaultAsync(d => d.Id == id, cancellationToken);

    public async Task<IReadOnlyList<Document>> GetAllAsync(
        IReadOnlyList<string>? allowedLabels,
        CancellationToken cancellationToken = default)
        => await _db.Documents
            .AsNoTracking()
            .Include(d => d.Labels)
            .WhereVisibleTo(allowedLabels)
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<DocumentChunk>> GetChunksForSearchAsync(
        string embeddingModelId,
        IReadOnlyList<string>? allowedLabels,
        IReadOnlyList<DocumentType>? documentTypes = null,
        CancellationToken cancellationToken = default)
    {
        // Only documents indexed with the CURRENT model, and visible to the caller, take part.
        // The visibility rule is applied on the documents, then chunks are taken from those documents.
        IQueryable<Document> visibleDocuments = _db.Documents
            .WhereVisibleTo(allowedLabels)
            .Where(d => d.EmbeddingModel == embeddingModelId);

        IQueryable<DocumentChunk> query = _db.DocumentChunks
            .AsNoTracking()
            .Include(c => c.Document)
            .Where(c => visibleDocuments.Contains(c.Document!));

        // Optional filter: restrict to chunks whose parent document is of the given type(s).
        if (documentTypes != null && documentTypes.Count > 0)
            query = query.Where(c => documentTypes.Contains(c.Document!.Type));

        return await query.ToListAsync(cancellationToken);
    }


    public async Task<Document?> GetByFileHashAsync(string fileHash, CancellationToken cancellationToken = default)
        => await _db.Documents
            .FirstOrDefaultAsync(d => d.FileHash == fileHash, cancellationToken);


    public async Task<int> GetChunksCountAsync(Guid documentId, CancellationToken cancellationToken = default)
        => await _db.DocumentChunks
            .CountAsync(c => c.DocumentId == documentId, cancellationToken);

    public async Task<int> CountIndexedWithOtherModelAsync(
        string embeddingModelId,
        CancellationToken cancellationToken = default)
        => await _db.Documents
            .CountAsync(
                d => d.IndexingStatus == IndexingStatus.Indexed && d.EmbeddingModel != embeddingModelId,
                cancellationToken);

    public async Task<Document?> GetByIdWithChunksAsync(Guid id, CancellationToken cancellationToken = default)
        // No AsNoTracking here: the caller (ReplaceAsync) will modify/remove these chunks, so they
        // must be tracked for the Unit of Work to detect and commit the changes.
        => await _db.Documents
            .Include(d => d.Chunks)
            .Include(d => d.Labels)
            .FirstOrDefaultAsync(d => d.Id == id, cancellationToken);



    // ---- Writes (stage only; committed by IUnitOfWork.SaveChangesAsync) ----

    public void Add(Document document)
        => _db.Documents.Add(document);

    public void Update(Document document)
        => _db.Documents.Update(document);

    public void Delete(Document document)
        => _db.Documents.Remove(document);

    public void RemoveChunks(IEnumerable<DocumentChunk> chunks)
        => _db.DocumentChunks.RemoveRange(chunks);

}

