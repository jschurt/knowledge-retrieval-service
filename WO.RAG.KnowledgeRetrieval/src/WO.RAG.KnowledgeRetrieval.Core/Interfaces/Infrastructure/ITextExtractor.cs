using WO.RAG.KnowledgeRetrieval.Core.Models;

namespace WO.RAG.KnowledgeRetrieval.Core.Interfaces.Infrastructure;

/// <summary>
/// Extracts text from a document of a specific format (PDF, TXT, Markdown, HTML, ...),
/// preserving page information when the format has pages. Each concrete implementation handles
/// one or more formats and declares which file extensions it supports, so a selector can pick
/// the right extractor for a given file. This is a capability the domain REQUIRES.
/// </summary>
public interface ITextExtractor
{
    /// <summary>
    /// File extensions this extractor supports, lowercase and including the dot (e.g., ".pdf").
    /// Used by the selector to route a file to the right extractor.
    /// </summary>
    IReadOnlyCollection<string> SupportedExtensions { get; }

    /// <summary>
    /// Extracts the text from the given document stream.
    /// </summary>
    /// <param name="content">The document content as a stream (not loaded fully into memory).</param>
    /// <param name="cancellationToken">Token to cancel the (potentially long) operation.</param>
    /// <returns>
    /// An ExtractionResult with the extracted text (one unit per page for paged formats like PDF,
    /// or a single unit for non-paged formats) and the total page count when applicable.
    /// </returns>
    Task<ExtractionResult> ExtractAsync(
        Stream content,
        CancellationToken cancellationToken = default);
}
