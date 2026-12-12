using Microsoft.SemanticKernel.Text;
using WO.RAG.KnowledgeRetrieval.Core.Interfaces.Infrastructure;
using WO.RAG.KnowledgeRetrieval.Core.Models;

namespace WO.RAG.KnowledgeRetrieval.Infrastructure.DocumentExtraction;

/// <summary>
/// Splits a page's text into overlapping chunks using Semantic Kernel's TextChunker.
/// Works per page, so every chunk keeps the page's exact page number.
/// Semantic Kernel already merges a too-short trailing chunk into the previous one internally
/// (before applying overlap), so we do not repeat that logic here.
/// Known limitation: because we chunk one page at a time (to keep an exact page number), a
/// paragraph that spans a page break is split across two chunks. See DECISIONS.md (cross-page
/// boundary) — deferred until search metrics justify the extra complexity.
/// </summary>
#pragma warning disable SKEXP0050 // TextChunker is an experimental Semantic Kernel API.
public class TextChunker : ITextChunker
{
    public IReadOnlyList<TextChunk> Chunk(
        ExtractedText page,
        int maxTokens = 384,
        int overlapTokens = 50)
    {
        if (string.IsNullOrWhiteSpace(page.Text))
            return [];

        // Semantic Kernel splits from a list of lines. Feeding the whole text as a single line
        // lets SK decide the cut points internally, driven purely by the token count.
        var lines = new[] { page.Text };

        // SK's "paragraphs" are NOT literary paragraphs: they are token-sized output chunks.
        // So this call means "split the text into chunks bounded by maxTokens, repeating
        // overlapTokens of text between consecutive chunks so context is not lost at the cut".
        var rawChunks = Microsoft.SemanticKernel.Text.TextChunker
            .SplitPlainTextParagraphs(lines, maxTokens, overlapTokens);

        // Wrap each resulting text in a TextChunk carrying this page's number.
        var result = new List<TextChunk>(rawChunks.Count);
        foreach (var text in rawChunks)
            result.Add(new TextChunk(page.PageNumber, text));

        return result;
    }
}
#pragma warning restore SKEXP0050
