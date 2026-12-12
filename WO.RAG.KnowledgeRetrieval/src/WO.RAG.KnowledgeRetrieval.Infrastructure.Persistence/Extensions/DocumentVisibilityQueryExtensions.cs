
using WO.RAG.KnowledgeRetrieval.Core.Entities;
using WO.RAG.KnowledgeRetrieval.Core.Helpers;

namespace WO.RAG.KnowledgeRetrieval.Infrastructure.Persistence.Extensions;

/// <summary>
/// The single place that implements the visibility rule in queries, so list, detail, download and search
/// can never disagree. It is a convenience filter, not a security barrier.
/// </summary>
public static class DocumentVisibilityQueryExtensions
{
    /// <summary>
    /// Restricts documents to those the caller may see:
    /// allowedLabels == null  -> no restriction (the caller sees everything);
    /// otherwise              -> documents WITHOUT labels, or sharing at least one label with the list.
    /// An empty list therefore means "only documents without labels".
    /// </summary>
    public static IQueryable<Document> WhereVisibleTo(
        this IQueryable<Document> documents,
        IReadOnlyList<string>? allowedLabels)
    {
        if (allowedLabels is null)
            return documents;

        // Normalize again here, where the comparison happens, so a caller that forgot to do it
        // cannot cause a silent mismatch ("Staff" vs "staff").
        var allowed = LabelNormalizer.NormalizeAll(allowedLabels).ToList();

        return documents.Where(d =>
            !d.Labels.Any() ||
            d.Labels.Any(l => allowed.Contains(l.Label)));
    }
}
