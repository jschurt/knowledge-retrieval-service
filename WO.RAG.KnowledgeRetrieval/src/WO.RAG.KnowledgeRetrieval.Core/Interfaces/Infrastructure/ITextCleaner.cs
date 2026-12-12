using WO.RAG.KnowledgeRetrieval.Core.Models;

namespace WO.RAG.KnowledgeRetrieval.Core.Interfaces.Infrastructure;

/// <summary>
/// Cleans raw text extracted from a PDF before chunking: removes noise such as
/// repeated headers/footers, page numbers, and excessive line breaks.
/// Operates on the whole document (all pages at once) so implementations can detect
/// repeated header/footer text across pages. Page numbers are preserved.
/// This is a capability the domain REQUIRES; implemented by the PDF infrastructure layer.
/// </summary>
public interface ITextCleaner
{
    /// <summary>
    /// Cleans the text of every page, preserving each page's number.
    /// </summary>
    /// <param name="pages">All extracted pages of the document, in page order.</param>
    /// <returns>The cleaned pages, in the same order, with page numbers preserved.</returns>
    IReadOnlyList<ExtractedText> Clean(IReadOnlyList<ExtractedText> pages);
}
