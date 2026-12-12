using Microsoft.Extensions.Logging;
using System.Diagnostics;
using WO.RAG.KnowledgeRetrieval.Core.DTOs.Requests;
using WO.RAG.KnowledgeRetrieval.Core.DTOs.Responses;
using WO.RAG.KnowledgeRetrieval.Core.Entities;
using WO.RAG.KnowledgeRetrieval.Core.Enums;
using WO.RAG.KnowledgeRetrieval.Core.Hashing;
using WO.RAG.KnowledgeRetrieval.Core.Helpers;
using WO.RAG.KnowledgeRetrieval.Core.Interfaces.Infrastructure;
using WO.RAG.KnowledgeRetrieval.Core.Interfaces.Services;
using WO.RAG.KnowledgeRetrieval.Core.Models;
using WO.RAG.KnowledgeRetrieval.Core.Results;
using WO.RAG.KnowledgeRetrieval.Core.Validation;

namespace WO.RAG.KnowledgeRetrieval.Application.UseCases;

/// <summary>
/// Application service that ingests documents. It orchestrates the ingestion flow
/// (validate -> hash/dedup -> process -> store file -> persist). The heavy pipeline 
/// (extract -> clean -> chunk -> embed) is delegated to IDocumentProcessor, 
/// keeping this service lean. 
/// Outcomes are returned as a Result: success carries an IngestionResult; 
/// failure carries the errors (e.g., validation).
/// </summary>
public class DocumentIngestionService(
    IDomainValidator<DocumentUploadRequest> _validator,
    IDocumentProcessor _documentProcessor,
    IFileStorage _fileStorage,
    IDocumentRepository _repository,
    IUnitOfWork _unitOfWork,
    IIndexingSettings _indexingSettings,
    ILogger<DocumentIngestionService> _logger) : IDocumentIngestionService
{
    /// <summary>
    /// The error returned when an operation needs indexing but it is disabled on this instance
    /// (mapped to HTTP 501). Kept in one place so every operation reports it the same way.
    /// </summary>
    private static DomainError IndexingDisabledError() => new(
        DomainErrorType.FeatureDisabled,
        "Indexing is disabled on this service. Documents can only be stored, not indexed.");


    public async Task<Result<IngestionResult>> IngestAsync(
        Stream content,
        DocumentUploadRequest request,
        CancellationToken cancellationToken = default)
    {

        // A logging scope attaches this business context (file name, type) to EVERY log written
        // during this ingestion — including errors logged higher up (e.g., the global handler).
        // The HTTP/request context (correlation id, user) is added separately by the API layer.
        using var scope = _logger.BeginScope(new Dictionary<string, object>
        {
            ["FileName"] = request.FileName,
            ["DocumentType"] = request.Type,
        });

        _logger.LogInformation("Starting ingestion");

        // 1. Validate the request (business rules). Stop early if invalid.
        var validation = _validator.Validate(request);
        if (validation.IsFailure)
        {
            _logger.LogWarning(
                "Ingestion of {FileName} rejected by validation: {ValidationErrors}",
                request.FileName,
                string.Join("; ", validation.Errors.Select(e => $"{e.Field}: {e.Message}")));

            return Result<IngestionResult>.Failure(validation.Errors);
        }

        // 1b. Asking to index while indexing is disabled is refused up front (501). Store-only uploads
        //     (IndexDocumentForSearch = false) still work.
        if (request.IndexDocumentForSearch && !_indexingSettings.IsEnabled)
        {
            _logger.LogWarning("Ingestion of {FileName} rejected: indexing was requested but is disabled.", request.FileName);
            return Result<IngestionResult>.Failure(IndexingDisabledError());
        }

        // 2. Compute the content hash (rewinds the stream afterwards so it can be reused).
        string fileHash = await FileHasher.ComputeSha256Async(content, cancellationToken);

        // 3. Deduplication: if a document with the same content already exists, skip reprocessing.
        var existing = await _repository.GetByFileHashAsync(fileHash, cancellationToken);
        if (existing is not null)
        {
            int chunkCount = await _repository.GetChunksCountAsync(existing.Id, cancellationToken);

            _logger.LogInformation(
                "Duplicate detected for {FileName}: matches existing document {DocumentId}. Skipping reprocessing.",
                request.FileName, existing.Id);

            return Result<IngestionResult>.Success(new IngestionResult(
                Status: IngestionStatus.Duplicate,
                DocumentId: existing.Id,
                FileName: existing.FileName,
                TotalPages: existing.TotalPages,
                ChunkCount: chunkCount));
        }

        ProcessingResult? processed = null;
        if (request.IndexDocumentForSearch)
        { 

            // 4. Process the document (extract -> clean -> chunk -> embed).
            var processing = await _documentProcessor.ProcessAsync(content, request.FileName, cancellationToken);
            if (processing.IsFailure)
            {
                _logger.LogWarning(
                    "Ingestion of {FileName} failed during processing: {ProcessingErrors}",
                    request.FileName,
                    string.Join("; ", processing.Errors.Select(e => $"{e.Field}: {e.Message}")));

                return Result<IngestionResult>.Failure(processing.Errors);
            }

            processed = processing.Value;

            // 5. Reject documents that produced no extractable text (e.g., scanned/image-only PDFs).
            if (processed.Chunks.Count == 0)
            {
                _logger.LogWarning("Ingestion of {FileName} rejected: no extractable text (0 chunks).", request.FileName);

                return Result<IngestionResult>.Failure(new DomainError(
                    DomainErrorType.Validation,
                    "The document produced no extractable text and cannot be ingested."));
            }
        }

        // 6. Build the document (metadata + total pages). Id is generated by the entity.
        var document = new Document
        {
            FileName = request.FileName,
            FileHash = fileHash,
            Type = request.Type,
            Description = request.Description,
            TotalPages = processed?.TotalPages,
            FileSizeBytes = content.Length,
            // Set before saving: the status and the chunks are written in the same transaction, so the
            // document can never be saved as Indexed without its chunks (or the other way around).
            IndexingStatus = processed != null ? IndexingStatus.Indexed: IndexingStatus.NotIndexed,
            // Which model produced the vectors; null when the document was only stored.
            EmbeddingModel = processed?.EmbeddingModelId,
            UploadedAt = DateTimeOffset.UtcNow,
        };

        // Visibility labels: normalized (trimmed, lower-case, no duplicates). No labels = visible to everyone.
        foreach (var label in LabelNormalizer.NormalizeAll(request.VisibilityLabels))
            document.Labels.Add(new DocumentLabel { DocumentId = document.Id, Label = label });


        // 7. Save the physical file (rewind first, since processing consumed the stream).
        if (content.CanSeek)
            content.Position = 0;

        var extension = Path.GetExtension(request.FileName);
        document.StoragePath = await _fileStorage.SaveAsync(content, document.Id, extension, cancellationToken);

        // 8. Build the chunks from the processed results.
        document.Chunks = processed != null ? processed.Chunks
            .Select(pc => new DocumentChunk
            {
                DocumentId = document.Id,
                Content = pc.Chunk.Content,
                PageNumber = pc.Chunk.PageNumber,
                Embedding = pc.Embedding,
            })
            .ToList() : [];

        // 9. Persist (stage + commit). If the DB fails, remove the orphaned file (compensation).
        _repository.Add(document);
        try
        {
            await _unitOfWork.SaveChangesAsync(cancellationToken);
        }
        catch
        {
            await _fileStorage.DeleteAsync(document.StoragePath, cancellationToken);
            throw; // unexpected DB failure — let it bubble up (genuinely exceptional)
        }

        _logger.LogInformation(
            "Ingested {FileName} as document {DocumentId} ({ChunkCount} chunks, {TotalPages} pages).",
            request.FileName, document.Id, document.Chunks.Count, processed?.TotalPages);

        // 10. Return success.
        return Result<IngestionResult>.Success(new IngestionResult(
            Status: IngestionStatus.Created,
            DocumentId: document.Id,
            FileName: document.FileName,
            TotalPages: document.TotalPages,
            ChunkCount: document.Chunks.Count));

    }


    public async Task<Result<IngestionResult>> ReplaceAsync(
        Guid id,
        Stream content,
        DocumentUploadRequest request,
        CancellationToken cancellationToken = default)
    {
        using var scope = _logger.BeginScope(new Dictionary<string, object>
        {
            ["DocumentId"] = id,
            ["FileName"] = request.FileName,
            ["DocumentType"] = request.Type,
        });

        _logger.LogInformation("Starting document replacement");

        // 1. Validate the request (business rules).
        var validation = _validator.Validate(request);
        if (validation.IsFailure)
        {
            _logger.LogWarning(
                "Replacement rejected by validation: {ValidationErrors}",
                string.Join("; ", validation.Errors.Select(e => $"{e.Field}: {e.Message}")));
            
            return Result<IngestionResult>.Failure(validation.Errors);
        }

        // 1b. Asking to index while indexing is disabled is refused up front (501).
        if (request.IndexDocumentForSearch && !_indexingSettings.IsEnabled)
        {
            _logger.LogWarning("Replacement rejected: indexing was requested but is disabled.");
            return Result<IngestionResult>.Failure(IndexingDisabledError());
        }

        // 2. Load the existing document WITH its chunks (needed to remove the old chunks).
        var document = await _repository.GetByIdWithChunksAsync(id, cancellationToken);
        if (document is null)
        {
            _logger.LogWarning("Replacement failed: document {DocumentId} not found.", id);
            
            return Result<IngestionResult>.Failure(new DomainError(
                DomainErrorType.NotFound, $"Document {id} was not found."));
        }

        // 3. Compute the new content hash.
        string newHash = await FileHasher.ComputeSha256Async(content, cancellationToken);

        // 4a. Same content as the current version? Nothing to update.
        if (newHash == document.FileHash)
        {
            _logger.LogInformation("Replacement skipped: new content is identical to the current version.");

            return Result<IngestionResult>.Success(
                new IngestionResult(
                    Status: IngestionStatus.Updated, // unchanged; still the current version
                    DocumentId: document.Id,
                    FileName: document.FileName,
                    TotalPages: document.TotalPages,
                    ChunkCount: document.Chunks.Count   // already loaded — no DB query needed
                )
            ); 
        }

        // 4b. Content matches a DIFFERENT existing document? Likely the user picked the wrong target.
        var clash = await _repository.GetByFileHashAsync(newHash, cancellationToken);
        if (clash is not null && clash.Id != document.Id)
        {
            _logger.LogWarning("Replacement rejected: content already exists as document {ClashingDocumentId}.", clash.Id);
            
            return Result<IngestionResult>.Failure(new DomainError(
                DomainErrorType.Conflict,
                "This content already exists as another document."));
        }

        ProcessingResult? processed = null;

        if(request.IndexDocumentForSearch)
        {
            // 5. Process the new content (extract -> clean -> chunk -> embed).
            var processing = await _documentProcessor.ProcessAsync(content, request.FileName, cancellationToken);
            if (processing.IsFailure)
            {
                _logger.LogWarning(
                    "Replacement failed during processing: {ProcessingErrors}",
                    string.Join("; ", processing.Errors.Select(e => $"{e.Field}: {e.Message}")));

                return Result<IngestionResult>.Failure(processing.Errors);
            }

            processed = processing.Value;

            // 6. Reject if no extractable text.
            if (processed.Chunks.Count == 0)
            {
                _logger.LogWarning("Replacement rejected: no extractable text (0 chunks).");
                return Result<IngestionResult>.Failure(
                    new DomainError(
                            DomainErrorType.Validation,
                            "The document produced no extractable text and cannot be ingested."
                        )
                    );
            }

        }

        // 7. Remove the old chunks (staged) and update the document's metadata (Id is preserved).
        _repository.RemoveChunks(document.Chunks);

        document.FileName = request.FileName;
        document.FileHash = newHash;
        document.Type = request.Type;
        document.Description = request.Description;
        document.TotalPages = processed?.TotalPages;
        document.FileSizeBytes = content.Length;
        // The status follows what was actually processed: Indexed when the new content was indexed,
        // NotIndexed when it was only stored. The old chunks are always removed above, because they
        // describe the previous content and would make search return stale text.
        document.IndexingStatus = processed != null ? IndexingStatus.Indexed : IndexingStatus.NotIndexed;
        document.EmbeddingModel = processed?.EmbeddingModelId;
        document.UploadedAt = DateTimeOffset.UtcNow;

        // 8. Add the new chunks.
        document.Chunks = processed != null ? processed.Chunks
            .Select(pc => new DocumentChunk
            {
                DocumentId = document.Id,
                Content = pc.Chunk.Content,
                PageNumber = pc.Chunk.PageNumber,
                Embedding = pc.Embedding,
            })
            .ToList() : [];

        // Visibility labels: null means "keep the current ones". A list (even empty) sets the final set,
        // so we compare it with the current labels and only touch what changed: remove what left and
        // add what is new.
        if (request.VisibilityLabels is not null)
        {
            var wanted = LabelNormalizer.NormalizeAll(request.VisibilityLabels).ToHashSet();

            foreach (var existing in document.Labels.Where(l => !wanted.Contains(l.Label)).ToList())
                document.Labels.Remove(existing);

            var current = document.Labels.Select(l => l.Label).ToHashSet();
            foreach (var label in wanted.Where(l => !current.Contains(l)))
                document.Labels.Add(new DocumentLabel { DocumentId = document.Id, Label = label });
        }

        // 9. Swap the physical file (rewind first). Keep the old path to delete after a successful save.
        if (content.CanSeek)
            content.Position = 0;

        string oldStoragePath = document.StoragePath;
        var extension = Path.GetExtension(request.FileName);
        document.StoragePath = await _fileStorage.SaveAsync(content, document.Id, extension, cancellationToken);

        // 10. Commit everything in one transaction (old chunks removed + new chunks added + metadata
        //     updated). This is the Unit of Work in action: multiple changes, one atomic SaveChanges.
        // No explicit Update: the document was loaded tracked (GetByIdWithChunksAsync), so EF already
        // sees the changed fields, the removed old chunks and the new chunks on SaveChanges.
        try
        {
            await _unitOfWork.SaveChangesAsync(cancellationToken);
        }
        catch
        {
            // DB failed: remove the NEW file we just saved (compensation), keep the old state intact.
            await _fileStorage.DeleteAsync(document.StoragePath, cancellationToken);
            throw;
        }

        // 11. DB committed successfully — now it is safe to delete the OLD file (if the path changed).
        if (!string.Equals(oldStoragePath, document.StoragePath, StringComparison.Ordinal))
            await _fileStorage.DeleteAsync(oldStoragePath, cancellationToken);

        _logger.LogInformation(
            "Replaced document {DocumentId} ({ChunkCount} chunks, {TotalPages} pages).",
            document.Id, document.Chunks.Count, processed?.TotalPages);

        // 12. Return success (Updated).
        return Result<IngestionResult>.Success(
            new IngestionResult(
                Status: IngestionStatus.Updated,
                DocumentId: document.Id,
                FileName: document.FileName,
                TotalPages: document.TotalPages,
                ChunkCount: document.Chunks.Count
            )
        );
    }

    public async Task<Result<IngestionResult>> IndexAsync(Guid id, CancellationToken cancellationToken = default)
    {
        using var scope = _logger.BeginScope(new Dictionary<string, object>
        {
            ["DocumentId"] = id,
        });

        _logger.LogInformation("Starting document indexing");

        // 0. Indexing is the whole point of this operation: when it is disabled, refuse (501) before
        //    touching the database or the stored file.
        if (!_indexingSettings.IsEnabled)
        {
            _logger.LogWarning("Indexing of document {DocumentId} rejected: indexing is disabled.", id);
            return Result<IngestionResult>.Failure(IndexingDisabledError());
        }

        // 1. Load the existing document WITH its chunks.
        var document = await _repository.GetByIdWithChunksAsync(id, cancellationToken);
        if (document is null)
        {
            _logger.LogWarning("Indexing failed: document {DocumentId} not found.", id);

            return Result<IngestionResult>.Failure(new DomainError(
                DomainErrorType.NotFound, $"Document {id} was not found."));
        }

        // 2. Check if document is already indexed.
        if (document.IndexingStatus == IndexingStatus.Indexed)
        {

            return Result<IngestionResult>.Success(
                new IngestionResult(
                    Status: IngestionStatus.Updated,
                    DocumentId: document.Id,
                    FileName: document.FileName,
                    TotalPages: document.TotalPages,
                    ChunkCount: document.Chunks.Count
                )
            );

        }

        // 3. Open the stored file. This method both opens AND closes the stream: the processor
        //    consumes it here and nobody downstream owns it. (The download endpoint is different:
        //    there the stream is handed to the caller, which disposes it after the response is sent.)
        //    The try/catch is kept narrow on purpose: it wraps only the call that can throw
        //    FileNotFoundException, so an unrelated failure during processing is not mislabeled
        //    as "the file is missing".
        Stream content;
        try
        {
            content = await _fileStorage.OpenReadAsync(document.StoragePath, cancellationToken);
        }
        catch (FileNotFoundException ex)
        {
            // The DB says the document exists, but its file is missing on disk: an inconsistency
            // (orphan record) worth investigating. We log it at Error level, but return a clean
            // NotFound (404) to the client rather than a 500.
            _logger.LogError(ex,
                "Inconsistency: document {DocumentId} exists but its file {StoragePath} is missing.",
                id, document.StoragePath);

            return Result<IngestionResult>.Failure(new DomainError(
                DomainErrorType.NotFound, $"The file for document {id} is not available."));
        }


        // 4. Process the document (extract -> clean -> chunk -> embed).
        //    The stream only needs to stay open while the processor reads it, so the `await using`
        //    block covers just this call. When the closing brace is reached, the stream is closed.
        Result<ProcessingResult> processing;
        await using (content)
        {
            processing = await _documentProcessor.ProcessAsync(content, document.FileName, cancellationToken);
        }

        if (processing.IsFailure)
        {
            _logger.LogWarning(
                "Indexing of {FileName} failed during processing: {ProcessingErrors}",
                document.FileName,
                string.Join("; ", processing.Errors.Select(e => $"{e.Field}: {e.Message}")));

            return Result<IngestionResult>.Failure(processing.Errors);
        }

        var processed = processing.Value;

        // 5. Reject documents that produced no extractable text (e.g., scanned/image-only PDFs).
        if (processed.Chunks.Count == 0)
        {
            _logger.LogWarning("Ingestion of {FileName} rejected: no extractable text (0 chunks).", document.FileName);

            return Result<IngestionResult>.Failure(new DomainError(
                DomainErrorType.Validation,
                "The document produced no extractable text and cannot be ingested."));
        }

        // 6. Update the document. The status is set BEFORE saving so that the status and the chunks
        //    are written in the same transaction: the document can never be Indexed without its chunks.
        document.TotalPages = processed.TotalPages;
        document.IndexingStatus = IndexingStatus.Indexed;
        document.EmbeddingModel = processed.EmbeddingModelId;

        // 7. Add the new chunks. The document was NotIndexed, so it had no chunks before.
        document.Chunks = processed.Chunks
            .Select(pc => new DocumentChunk
            {
                DocumentId = document.Id,
                Content = pc.Chunk.Content,
                PageNumber = pc.Chunk.PageNumber,
                Embedding = pc.Embedding,
            })
            .ToList();

        // 8. Commit in one transaction. No file cleanup on failure: the file already existed
        //    before this operation and must be kept.
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        _logger.LogInformation(
            "Indexed document {DocumentId} ({ChunkCount} chunks, {TotalPages} pages).",
            document.Id, document.Chunks.Count, document.TotalPages);

        // 9. Return success (Updated).
        return Result<IngestionResult>.Success(
            new IngestionResult(
                Status: IngestionStatus.Updated,
                DocumentId: document.Id,
                FileName: document.FileName,
                TotalPages: document.TotalPages,
                ChunkCount: document.Chunks.Count
            )
        );

    }

    public async Task<Result> UnindexAsync(Guid id, CancellationToken cancellationToken = default)
    {
        using var scope = _logger.BeginScope(new Dictionary<string, object>
        {
            ["DocumentId"] = id,
        });

        _logger.LogInformation("Starting document unindexing");

        // 1. Load the existing document WITH its chunks.
        var document = await _repository.GetByIdWithChunksAsync(id, cancellationToken);
        if (document is null)
        {
            _logger.LogWarning("Unindexing failed: document {DocumentId} not found.", id);

            return Result.Failure(new DomainError(DomainErrorType.NotFound, $"Document {id} was not found."));

        }

        // 2. Check if document is not indexed.
        if (document.IndexingStatus == IndexingStatus.NotIndexed)
        {

            return Result.Success(); 

        }

        // 3. Removing chuncks. The status is set BEFORE saving so that the status and the chunks
        //    are removed in the same transaction.
        _repository.RemoveChunks(document.Chunks);
        document.IndexingStatus = IndexingStatus.NotIndexed;
        document.EmbeddingModel = null; // no vectors left, so no model to remember


        // 4. Commit in one transaction. No file cleanup on failure: the file already existed
        //    before this operation and must be kept.
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        _logger.LogInformation(
            "Unindexed document {DocumentId} successfully.",
            document.Id);

        return Result.Success();

    }
}
