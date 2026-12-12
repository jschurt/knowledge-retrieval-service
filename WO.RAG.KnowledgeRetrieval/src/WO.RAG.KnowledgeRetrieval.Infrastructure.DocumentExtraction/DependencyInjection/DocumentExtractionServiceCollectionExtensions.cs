using Microsoft.Extensions.DependencyInjection;
using WO.RAG.KnowledgeRetrieval.Core.Interfaces.Infrastructure;
using WO.RAG.KnowledgeRetrieval.Infrastructure.DocumentExtraction.Extractors;

namespace WO.RAG.KnowledgeRetrieval.Infrastructure.DocumentExtraction.DependencyInjection;

/// <summary>
/// Registers the document-extraction layer: all text extractors (as a collection), the extractor
/// selector, the text cleaner, and the chunker. All are stateless and thread-safe, so singletons.
/// To support a new format later, add its extractor as another ITextExtractor here — the selector
/// picks it up automatically via IEnumerable&lt;ITextExtractor>.
/// </summary>
public static class DocumentExtractionServiceCollectionExtensions
{
    public static IServiceCollection AddDocumentExtraction(this IServiceCollection services)
    {
        // Register EACH extractor against the SAME service type (ITextExtractor). The container then
        // injects ALL of them as IEnumerable<ITextExtractor> into the selector.
        services.AddSingleton<ITextExtractor, PlainTextExtractor>();
        services.AddSingleton<ITextExtractor, HtmlTextExtractor>();
        services.AddSingleton<ITextExtractor, PdfTextExtractor>();

        // The selector receives IEnumerable<ITextExtractor> (all three above) and picks by extension.
        services.AddSingleton<ITextExtractorSelector, TextExtractorSelector>();

        // Cleaner and chunker: stateless helpers.
        services.AddSingleton<ITextCleaner, TextCleaner>();
        services.AddSingleton<ITextChunker, TextChunker>();

        return services;
    }
}
