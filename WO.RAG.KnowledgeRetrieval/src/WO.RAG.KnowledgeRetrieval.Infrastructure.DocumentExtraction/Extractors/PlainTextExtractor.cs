using WO.RAG.KnowledgeRetrieval.Core.Interfaces.Infrastructure;
using WO.RAG.KnowledgeRetrieval.Core.Models;

namespace WO.RAG.KnowledgeRetrieval.Infrastructure.DocumentExtraction.Extractors;

/// <summary>
/// Extracts text from plain-text formats (.txt and .md), which are read as-is. There is no page
/// concept, so the whole content becomes a single ExtractedText with a null page number, and
/// TotalPages is null. Markdown markup (#, *, etc.) is kept here; stripping it, if ever needed,
/// is a concern for the text cleaner, not the extractor.
/// </summary>
public class PlainTextExtractor : ITextExtractor
{
    public IReadOnlyCollection<string> SupportedExtensions { get; } = [".txt", ".md"];

    public async Task<ExtractionResult> ExtractAsync(
        Stream content,
        CancellationToken cancellationToken = default)
    {
        // Guarantee we read from the beginning (we don't control the incoming position).
        if (content.CanSeek)
            content.Position = 0;

        string text;
        using (var reader = new StreamReader(content, leaveOpen: true))
        {
            text = await reader.ReadToEndAsync(cancellationToken);
        }  

        // Courtesy: leave the stream rewound for whoever reads it next.
        if (content.CanSeek)
            content.Position = 0;

        var pages = new List<ExtractedText> { new ExtractedText(PageNumber: null, Text: text) };
        return new ExtractionResult(pages, TotalPages: null);
    }

}
