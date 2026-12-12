using HtmlAgilityPack;
using WO.RAG.KnowledgeRetrieval.Core.Interfaces.Infrastructure;
using WO.RAG.KnowledgeRetrieval.Core.Models;

namespace WO.RAG.KnowledgeRetrieval.Infrastructure.DocumentExtraction.Extractors;

/// <summary>
/// Extracts visible text from HTML files, stripping tags and ignoring non-content nodes such as
/// script and style. Uses HtmlAgilityPack to parse real-world (possibly messy) HTML robustly —
/// regex-based tag stripping is avoided because it fails on real HTML. No page concept, so the
/// result is a single ExtractedText with a null page number and null TotalPages.
/// </summary>
public class HtmlTextExtractor : ITextExtractor
{
    public IReadOnlyCollection<string> SupportedExtensions { get; } = [".html", ".htm"];

    public async Task<ExtractionResult> ExtractAsync(
        Stream content,
        CancellationToken cancellationToken = default)
    {
        if (content.CanSeek)
            content.Position = 0;

        string html;
        using (var reader = new StreamReader(content, leaveOpen: true))
        {
            html = await reader.ReadToEndAsync(cancellationToken);
        }

        if (content.CanSeek)
            content.Position = 0;

        // Parse the HTML into a DOM, then pull out the visible text.
        var doc = new HtmlDocument();
        doc.LoadHtml(html);

        // Remove nodes that are not human-readable content (their text would be noise).
        var nodesToRemove = doc.DocumentNode.SelectNodes("//script|//style|//comment()");
        if (nodesToRemove != null)
        {
            foreach (var node in nodesToRemove)
                node.Remove();
        }

        // InnerText gives the concatenated visible text; HtmlDecode turns & etc. back into & etc.
        var text = HtmlEntity.DeEntitize(doc.DocumentNode.InnerText);

        var pages = new List<ExtractedText> { new ExtractedText(PageNumber: null, Text: text) };
        return new ExtractionResult(pages, TotalPages: null);
    }
}
