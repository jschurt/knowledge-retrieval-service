using Microsoft.Extensions.Logging;
using WO.RAG.KnowledgeRetrieval.Core.Enums;
using WO.RAG.KnowledgeRetrieval.Core.Interfaces.Infrastructure;
using WO.RAG.KnowledgeRetrieval.Core.Models;
using WO.RAG.KnowledgeRetrieval.Core.Results;

namespace WO.RAG.KnowledgeRetrieval.Application.UseCases;

/// <summary>
/// Orchestrates the full document-processing pipeline (select extractor -> extract -> clean ->
/// chunk -> embed). It owns no format-specific logic; it only composes the specialized pieces
/// in the right order and turns "unsupported format" into a failure Result instead of an exception.
/// </summary>
public class DocumentProcessor(
    ITextExtractorSelector _extractorSelector,
    ITextCleaner _textCleaner,
    ITextChunker _textChunker,
    IEmbeddingGenerator _embeddingGenerator,
    ILogger<DocumentProcessor> _logger) : IDocumentProcessor
{
    public async Task<Result<ProcessingResult>> ProcessAsync(
        Stream content,
        string fileName,
        CancellationToken cancellationToken = default)
    {
        // Step 1: pick the extractor for this file's format. Null means "no extractor
        // handles this extension" — a supported failure, not an exception.
        ITextExtractor? extractor = _extractorSelector.GetExtractor(fileName);
        if (extractor is null)
        {
            _logger.LogWarning("No extractor supports the file {FileName}", fileName);

            return Result<ProcessingResult>.Failure(
                new DomainError(
                    DomainErrorType.Validation,
                    $"Unsupported file format for '{fileName}'.",
                    nameof(fileName)));
        }

        // Step 2: extract the raw text (pages + total page count).
        // The extractor is responsible for rewinding the stream (stream policy).
        ExtractionResult extraction = await extractor.ExtractAsync(content, cancellationToken);

        // Step 3: clean every page (whole document at once, so implementations can detect
        // repeated headers/footers). Page numbers are preserved.
        IReadOnlyList<ExtractedText> cleanedPages = _textCleaner.Clean(extraction.Pages);

        // Step 4: chunk each cleaned page. The chunker works one page at a time so every chunk
        // keeps its exact page number; here we flatten all pages' chunks into a single list.
        var textChunks = new List<TextChunk>();
        foreach (ExtractedText page in cleanedPages)
        {
            IReadOnlyList<TextChunk> pageChunks = _textChunker.Chunk(page);
            textChunks.AddRange(pageChunks);
        }

        // A document with no chunks means nothing usable was extracted (e.g., a scanned/image-only
        // PDF). We reject it as a failure rather than persisting an empty, unsearchable document.
        if (textChunks.Count == 0)
        {
            _logger.LogWarning("No text chunks were produced for {FileName}", fileName);

            return Result<ProcessingResult>.Failure(
                new DomainError(
                    DomainErrorType.Validation,
                    $"No extractable text found in '{fileName}'. The file may be empty or image-only.",
                    nameof(fileName)));
        }

        // Step 5: embed all chunks in a single batch. Extract just the texts (the generator
        // takes strings, not TextChunks); batching is far cheaper than one inference per chunk.
        var chunkTexts = textChunks.Select(chunk => chunk.Content).ToList();
        IReadOnlyList<float[]> embeddings =
            await _embeddingGenerator.GenerateForIndexingAsync(chunkTexts, cancellationToken);

        // Contract guard: we are about to pair chunk[i] with embedding[i] by index, which is only
        // valid if both lists have the same length. The interface promises one vector per input,
        // in order — but we verify it rather than trust it: a mismatch here would silently store
        // embeddings against the wrong text, corrupting search. Fail loudly instead.
        if (embeddings.Count != textChunks.Count)
        {
            _logger.LogError(
                "Embedding count {EmbeddingCount} does not match chunk count {ChunkCount} for {FileName}",
                embeddings.Count, textChunks.Count, fileName);

            return Result<ProcessingResult>.Failure(
                new DomainError(
                    DomainErrorType.Failure,
                    "Embedding generation returned a mismatched number of vectors."));
        }

        // Step 6: pair each chunk with its embedding by index (safe now that counts match) and
        // wrap them as ProcessedChunk. A for-loop is used on purpose: we advance two parallel
        // lists in lockstep, which needs the shared index — a foreach over one list wouldn't.
        var processedChunks = new List<ProcessedChunk>(textChunks.Count);
        for (int i = 0; i < textChunks.Count; i++)
        {
            processedChunks.Add(new ProcessedChunk(textChunks[i], embeddings[i]));
        }

        // TotalPages comes from extraction (the real page count from the extractor, e.g. PdfPig),
        // not from cleanedPages — pages without text are dropped but still count toward the total.
        var result = new ProcessingResult(processedChunks, extraction.TotalPages, _embeddingGenerator.ModelId);
        return Result<ProcessingResult>.Success(result);

    }
}
