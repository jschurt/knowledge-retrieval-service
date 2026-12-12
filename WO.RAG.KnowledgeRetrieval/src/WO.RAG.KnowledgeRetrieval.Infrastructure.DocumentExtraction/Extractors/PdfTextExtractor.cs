using UglyToad.PdfPig;
using WO.RAG.KnowledgeRetrieval.Core.Interfaces.Infrastructure;
using WO.RAG.KnowledgeRetrieval.Core.Models;

namespace WO.RAG.KnowledgeRetrieval.Infrastructure.DocumentExtraction.Extractors;

/// <summary>
/// Extracts text from PDF files, one ExtractedText per page (preserving the real page number for
/// traceability). Uses PdfPig. TotalPages reflects the document's actual page count (which may be
/// higher than the number of pages that produced text, e.g., image-only/blank pages).
/// Note: PdfPig extracts embedded text only — it does not OCR scanned/image pages.
/// </summary>
public class PdfTextExtractor : ITextExtractor
{
    public IReadOnlyCollection<string> SupportedExtensions { get; } = [".pdf"];

    public Task<ExtractionResult> ExtractAsync(
        Stream content,
        CancellationToken cancellationToken = default)
    {
        if (content.CanSeek)
            content.Position = 0;

        var pages = new List<ExtractedText>();
        int totalPages;

        using (var document = PdfDocument.Open(content))
        {
            totalPages = document.NumberOfPages;

            // PdfPig pages are 1-based, matching how humans number pages.
            foreach (var page in document.GetPages())
            {
                cancellationToken.ThrowIfCancellationRequested();

                string pageText = page.Text;

                // Skip pages that produced no text (e.g., image-only pages); they add no chunks.
                if (!string.IsNullOrWhiteSpace(pageText))
                    pages.Add(new ExtractedText(PageNumber: page.Number, Text: pageText));
            }
        }

        if (content.CanSeek)
            content.Position = 0;

        return Task.FromResult(new ExtractionResult(pages, TotalPages: totalPages));
    }
}
