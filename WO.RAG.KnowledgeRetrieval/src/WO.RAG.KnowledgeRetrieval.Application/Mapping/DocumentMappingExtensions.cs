using WO.RAG.KnowledgeRetrieval.Core.DTOs.Responses;
using WO.RAG.KnowledgeRetrieval.Core.Entities;

namespace WO.RAG.KnowledgeRetrieval.Application.Mapping;

/// <summary>
/// Manual mappers from domain entities to API-facing DTOs. This lives in the Application layer
/// (not on the entity) so the domain stays unaware of how it is exposed. We map by hand — no
/// AutoMapper — because the project has few DTOs and explicit mapping is easy to read, debug,
/// and refactor.
/// </summary>
public static class DocumentMappingExtensions
{
    /// <summary>
    /// Projects a Document entity into a DocumentSummary (listing/detail response). Deliberately
    /// omits internal fields (FileHash, StoragePath) and the heavy Chunks collection, so the
    /// result is safe and cheap to serialize.
    /// </summary>
    public static DocumentSummary ToSummary(this Document document) =>
        new DocumentSummary(
            Id: document.Id,
            FileName: document.FileName,
            Type: document.Type,
            Description: document.Description,
            TotalPages: document.TotalPages,
            FileSizeBytes: document.FileSizeBytes,
            IndexingStatus: document.IndexingStatus,
            VisibilityLabels: document.Labels.Select(l => l.Label).Order().ToList(),
            UploadedAt: document.UploadedAt);
}
