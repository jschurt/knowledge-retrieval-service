using Microsoft.Extensions.Logging;
using WO.RAG.KnowledgeRetrieval.Application.Mapping;
using WO.RAG.KnowledgeRetrieval.Core.DTOs.Requests;
using WO.RAG.KnowledgeRetrieval.Core.DTOs.Responses;
using WO.RAG.KnowledgeRetrieval.Core.Entities;
using WO.RAG.KnowledgeRetrieval.Core.Enums;
using WO.RAG.KnowledgeRetrieval.Core.Helpers;
using WO.RAG.KnowledgeRetrieval.Core.Interfaces.Infrastructure;
using WO.RAG.KnowledgeRetrieval.Core.Interfaces.Services;
using WO.RAG.KnowledgeRetrieval.Core.Results;
using WO.RAG.KnowledgeRetrieval.Core.Validation;

namespace WO.RAG.KnowledgeRetrieval.Application.UseCases;

/// <summary>
/// Manages existing documents (list, detail, download, delete). The lightweight counterpart to
/// ingestion/search: it never reprocesses content. See <see cref="IDocumentManagementService"/>.
/// </summary>
public class DocumentManagementService(
    IDocumentRepository _repository,
    IFileStorage _fileStorage,
    IUnitOfWork _unitOfWork,
    IDomainValidator<DocumentUpdateRequest> _updateValidator,
    ILogger<DocumentManagementService> _logger) : IDocumentManagementService
{
    public async Task<IReadOnlyList<DocumentSummary>> ListAsync(
        IReadOnlyList<string>? allowedLabels,
        CancellationToken cancellationToken = default)
    {
        // Metadata only — GetAllAsync never loads chunks/vectors, so this stays lightweight.
        IReadOnlyList<Document> documents = await _repository.GetAllAsync(allowedLabels, cancellationToken);

        // Project each entity into a client-facing summary. ToList() materializes the projection
        // now (LINQ Select is lazy), returning a concrete list before the method returns.
        List<DocumentSummary> summaries = documents
            .Select(document => document.ToSummary())
            .ToList();

        _logger.LogInformation("Listed {Count} document(s).", summaries.Count);

        return summaries;
    }

    public async Task<Result<DocumentSummary>> GetByIdAsync(
        Guid id,
        IReadOnlyList<string>? allowedLabels,
        CancellationToken cancellationToken = default)
    {
        // Metadata only — GetByIdAsync does NOT load chunks (we only need summary fields).
        Document? document = await _repository.GetByIdAsync(id, allowedLabels, cancellationToken);

        if (document is null)
        {
            _logger.LogWarning("Document {DocumentId} not found.", id);

            return Result<DocumentSummary>.Failure(
                new DomainError(DomainErrorType.NotFound, $"Document {id} was not found.")
            );
        }

        return Result<DocumentSummary>.Success(document.ToSummary());
    }

    public async Task<Result<DocumentFileResult>> GetFileAsync(
        Guid id,
        IReadOnlyList<string>? allowedLabels,
        CancellationToken cancellationToken = default)
    {
        // 1. The document must exist in the database.
        Document? document = await _repository.GetByIdAsync(id, allowedLabels, cancellationToken);
        if (document is null)
        {
            _logger.LogWarning("File download failed: document {DocumentId} not found.", id);

            return Result<DocumentFileResult>.Failure(
                new DomainError(DomainErrorType.NotFound, $"Document {id} was not found.")
            );
        }

        // 2. Open the physical file. We deliberately do NOT wrap this stream in a `using`:
        //    ownership is transferred to the caller (the endpoint), which disposes it after the
        //    response is sent (see DocumentFileResult). Closing it here would break the download.
        try
        {
            Stream content = await _fileStorage.OpenReadAsync(document.StoragePath, cancellationToken);

            return Result<DocumentFileResult>.Success(
                new DocumentFileResult(content, document.FileName)
            );
        }
        catch (FileNotFoundException ex)
        {
            // The DB says the document exists, but its file is missing on disk — an inconsistency
            // (orphan record) worth investigating. We log it at Error level, but return a clean
            // NotFound (404) to the client rather than a 500.
            _logger.LogError(ex,
                "Inconsistency: document {DocumentId} exists but its file {StoragePath} is missing.",
                id, document.StoragePath);

            return Result<DocumentFileResult>.Failure(new DomainError(
                DomainErrorType.NotFound, $"The file for document {id} is not available."));
        }
    }

    public async Task<Result> DeleteAsync(Guid id, CancellationToken cancellationToken = default)
    {
        // 1. The document must exist.
        Document? document = await _repository.GetByIdAsync(id, null, cancellationToken);
        if (document is null)
        {
            _logger.LogWarning("Delete failed: document {DocumentId} not found.", id);

            return Result.Failure(new DomainError(DomainErrorType.NotFound, $"Document {id} was not found."));
        }

        // 2. Delete from the database FIRST. Delete() only stages the removal (chunks go
        //    with it via cascade delete); SaveChangesAsync commits it in one transaction. If this
        //    commit fails, nothing was removed, so we let the exception bubble up (-> 500).
        _repository.Delete(document);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        // 3. Then remove the physical file. The DB record is already gone, so the user's intent
        //    ("the document is deleted") is fulfilled. If this fails, we are left with a harmless
        //    ORPHAN file on disk: we log it at Error level for later cleanup, but still report
        //    success — reporting failure would be misleading (the document IS gone).
        try
        {
            await _fileStorage.DeleteAsync(document.StoragePath, cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex,
                "Document {DocumentId} was deleted from the database, but removing its file {StoragePath} " +
                "failed. An orphan file remains on disk and should be cleaned up.",
                id, document.StoragePath);
        }

        _logger.LogInformation("Deleted document {DocumentId}.", id);

        return Result.Success();
    }

    public async Task<Result<DocumentSummary>> UpdateAsync(
        Guid id,
        DocumentUpdateRequest request,
        CancellationToken cancellationToken = default)
    {
        // 1. Validate first (only the fields that are present are checked).
        var validation = _updateValidator.Validate(request);
        if (validation.IsFailure)
        {
            _logger.LogWarning("Update of document {DocumentId} rejected by validation.", id);
            return Result<DocumentSummary>.Failure(validation.Errors);
        }

        // 2. Load the document WITH its labels (tracked, so EF sees the changes). Updating is a management
        //    operation: the visibility filter is deliberately NOT applied (null = no restriction).
        Document? document = await _repository.GetByIdAsync(id, null, cancellationToken);
        if (document is null)
        {
            _logger.LogWarning("Update failed: document {DocumentId} not found.", id);
            return Result<DocumentSummary>.Failure(
                new DomainError(DomainErrorType.NotFound, $"Document {id} was not found."));
        }

        // 3. Apply only what was sent. An empty description clears it; labels, when present, replace the set.
        if (request.Description is not null)
            document.Description = request.Description.Length == 0 ? null : request.Description;

        if (request.Type.HasValue)
            document.Type = request.Type.Value;

        if (request.VisibilityLabels is not null)
        {
            var wanted = LabelNormalizer.NormalizeAll(request.VisibilityLabels).ToHashSet();

            foreach (var existing in document.Labels.Where(l => !wanted.Contains(l.Label)).ToList())
                document.Labels.Remove(existing);

            var current = document.Labels.Select(l => l.Label).ToHashSet();
            foreach (var label in wanted.Where(l => !current.Contains(l)))
                document.Labels.Add(new DocumentLabel { DocumentId = document.Id, Label = label });
        }
        // 4. One transaction: fields and labels together.
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        _logger.LogInformation("Updated metadata of document {DocumentId}.", id);
        return Result<DocumentSummary>.Success(document.ToSummary());
    }}
