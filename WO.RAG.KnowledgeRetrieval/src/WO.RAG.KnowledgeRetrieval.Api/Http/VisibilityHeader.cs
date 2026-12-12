using WO.RAG.KnowledgeRetrieval.Core.Helpers;

namespace WO.RAG.KnowledgeRetrieval.Api.Http;

/// <summary>
/// Reads which visibility labels the caller may see from the request. This is the only place that knows
/// where that information comes from (today an optional header), so changing the source later (a key per
/// application, a token) means changing this class only. It is a convenience filter, not security:
/// the value comes from the caller.
/// </summary>
public static class VisibilityHeader
{
    /// <summary>Name of the request header, e.g. "X-Visibility-Labels: staff,general".</summary>
    public const string Name = "X-Visibility-Labels";

    /// <summary>
    /// Returns the caller's labels, normalized:
    /// null = header absent (no filtering, the caller sees everything);
    /// empty list = header present but empty (only documents without labels);
    /// otherwise the labels listed (comma separated), in addition to documents without labels.
    /// </summary>
    public static IReadOnlyList<string>? Read(HttpRequest request)
    {
        if (!request.Headers.TryGetValue(Name, out var values))
            return null;

        // The header may be repeated and each value may hold several comma-separated labels.
        var raw = values.SelectMany(v => (v ?? string.Empty).Split(','));

        return LabelNormalizer.NormalizeAll(raw);
    }
}
