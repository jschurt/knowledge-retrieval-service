using WO.RAG.KnowledgeRetrieval.Core.Interfaces.Infrastructure;

namespace WO.RAG.KnowledgeRetrieval.Infrastructure.DocumentExtraction;

/// <summary>
/// Picks the text extractor that supports a given file's format, based on its extension.
/// Receives all registered ITextExtractor implementations via DI, so adding a new format is just
/// registering a new extractor — the selector picks it up automatically.
/// </summary>
public class TextExtractorSelector(IEnumerable<ITextExtractor> _extractors) : ITextExtractorSelector
{
    public ITextExtractor? GetExtractor(string fileName)
    {
        var extension = Path.GetExtension(fileName);

        if (string.IsNullOrEmpty(extension))
            return null;

        // Find the first extractor that declares support for this extension (case-insensitive).
        foreach (var extractor in _extractors)
        {
            foreach (var supported in extractor.SupportedExtensions)
            {
                if (string.Equals(supported, extension, StringComparison.OrdinalIgnoreCase))
                    return extractor;
            }
        }

        return null; // no extractor supports this format
    }
}
