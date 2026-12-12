using WO.RAG.KnowledgeRetrieval.Core.Models;
using WO.RAG.KnowledgeRetrieval.Core.Results;

namespace WO.RAG.KnowledgeRetrieval.Core.Interfaces.Infrastructure;

/// <summary>
/// Runs the full document-processing pipeline: selects the right extractor for the file's format,
/// extracts text, cleans it, splits it into chunks, and generates embeddings — returning chunks
/// ready to be persisted plus the document's page count. Encapsulating this keeps the ingestion
/// service lean and format-agnostic. This is a capability the domain REQUIRES.
/// </summary>
public interface IDocumentProcessor
{
    /// <summary>
    /// Processes a document into embedded chunks.
    /// </summary>
    /// <param name="content">The document content as a stream.</param>
    /// <param name="fileName">The file name (its extension selects the extractor, e.g., "manual.pdf").</param>
    /// <param name="cancellationToken">Token to cancel the (potentially long) operation.</param>
    /// <returns>
    /// Success with the processed chunks and total page count, or a failure — for example, when the
    /// file format is not supported (no extractor handles its extension).
    /// </returns>
    Task<Result<ProcessingResult>> ProcessAsync(
        Stream content,
        string fileName,
        CancellationToken cancellationToken = default);
}
