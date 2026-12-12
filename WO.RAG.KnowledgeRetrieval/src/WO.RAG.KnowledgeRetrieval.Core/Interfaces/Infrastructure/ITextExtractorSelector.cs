namespace WO.RAG.KnowledgeRetrieval.Core.Interfaces.Infrastructure;

/// <summary>
/// Selects the right text extractor for a given file, based on its format (file extension).
/// Lets the ingestion pipeline stay format-agnostic: it asks the selector for an extractor
/// instead of knowing the concrete extractors itself. This is a capability the domain REQUIRES.
/// </summary>
public interface ITextExtractorSelector
{
    /// <summary>
    /// Returns the extractor that supports the given file's format, or null if none does
    /// (i.e., the format is not supported). The caller decides how to treat "unsupported"
    /// (typically a validation error).
    /// </summary>
    /// <param name="fileName">The file name (its extension drives the choice, e.g., "manual.pdf").</param>
    ITextExtractor? GetExtractor(string fileName);
}
