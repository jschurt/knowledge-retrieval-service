namespace WO.RAG.KnowledgeRetrieval.Core.Models;

/// <summary>
/// The result of extracting text from a document: the text split into units (pages for paged
/// formats like PDF, or a single unit for non-paged formats), plus the document's total page
/// count when applicable.
/// </summary>
/// <param name="Pages">
/// The extracted text units, in reading order. One per page for paged formats; typically a
/// single unit for non-paged formats (TXT, MD, HTML).
/// </param>
/// <param name="TotalPages">
/// The total number of pages in the source document (from the extractor, e.g., PdfPig), or null
/// for formats without pages.
/// </param>
public record ExtractionResult(
    IReadOnlyList<ExtractedText> Pages,
    int? TotalPages);
