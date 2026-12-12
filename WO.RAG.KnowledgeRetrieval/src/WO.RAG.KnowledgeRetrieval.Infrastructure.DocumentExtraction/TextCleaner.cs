using System.Text.RegularExpressions;
using WO.RAG.KnowledgeRetrieval.Core.Interfaces.Infrastructure;
using WO.RAG.KnowledgeRetrieval.Core.Models;

namespace WO.RAG.KnowledgeRetrieval.Infrastructure.DocumentExtraction;

/// <summary>
/// Cleans extracted text before chunking. v1 normalizes whitespace noise (collapses excessive
/// spaces/tabs and blank lines, trims each page). It operates on all pages at once, which also
/// enables cross-page header/footer detection later — not implemented in v1.
/// </summary>
public class TextCleaner : ITextCleaner
{
    // Compiled once and reused. RegexOptions.Compiled makes repeated use faster.
    private static readonly Regex HorizontalWhitespace = new(@"[ \t]+", RegexOptions.Compiled);
    private static readonly Regex ExcessiveLineBreaks = new(@"(\r?\n){3,}", RegexOptions.Compiled);

    public IReadOnlyList<ExtractedText> Clean(IReadOnlyList<ExtractedText> pages)
    {
        var cleaned = new List<ExtractedText>(pages.Count);

        foreach (var page in pages)
        {
            var text = page.Text;

            // Collapse runs of spaces/tabs into a single space.
            text = HorizontalWhitespace.Replace(text, " ");

            // Collapse 3+ line breaks into two (preserve paragraph breaks, drop the excess).
            text = ExcessiveLineBreaks.Replace(text, "\n\n");

            // Trim leading/trailing whitespace.
            text = text.Trim();

            cleaned.Add(page with { Text = text });
        }

        return cleaned;
    }
}
