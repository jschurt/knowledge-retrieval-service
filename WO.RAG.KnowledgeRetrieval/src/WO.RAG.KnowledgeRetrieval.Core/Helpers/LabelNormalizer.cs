namespace WO.RAG.KnowledgeRetrieval.Core.Helpers;

/// <summary>
/// The single place that defines how visibility labels are normalized. Every path that stores or
/// compares labels (upload, replace, patch, and the read-side filter) must go through it, so that
/// " Staff ", "STAFF" and "staff" always mean the same label.
/// </summary>
public static class LabelNormalizer
{
    /// <summary>Maximum length of one label (matches the column size in the database).</summary>
    public const int MaxLabelLength = 50;

    /// <summary>Maximum number of labels on one document, to keep lists and queries small.</summary>
    public const int MaxLabelsPerDocument = 20;

    /// <summary>
    /// Normalizes one label: trims the ends and lower-cases it (invariant culture, so the result does
    /// not depend on the server's language settings).
    /// </summary>
    public static string Normalize(string label)
        => label.Trim().ToLowerInvariant();

    /// <summary>
    /// Normalizes a list: each label is normalized, empty ones are dropped and duplicates are removed
    /// (keeping the first occurrence order). A null list yields an empty one.
    /// </summary>
    public static IReadOnlyList<string> NormalizeAll(IEnumerable<string>? labels)
        => labels is null
            ? []
            : labels
                .Select(Normalize)
                .Where(l => l.Length > 0)
                .Distinct()
                .ToList();
}
