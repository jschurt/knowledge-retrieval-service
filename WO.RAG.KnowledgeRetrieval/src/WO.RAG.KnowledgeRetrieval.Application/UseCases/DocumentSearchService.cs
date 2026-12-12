using Microsoft.Extensions.Logging;
using WO.RAG.KnowledgeRetrieval.Core.DTOs.Requests;
using WO.RAG.KnowledgeRetrieval.Core.DTOs.Responses;
using WO.RAG.KnowledgeRetrieval.Core.Entities;
using WO.RAG.KnowledgeRetrieval.Core.Enums;
using WO.RAG.KnowledgeRetrieval.Core.Interfaces.Infrastructure;
using WO.RAG.KnowledgeRetrieval.Core.Interfaces.Services;
using WO.RAG.KnowledgeRetrieval.Core.Results;
using WO.RAG.KnowledgeRetrieval.Core.Validation;

namespace WO.RAG.KnowledgeRetrieval.Application.UseCases;

/// <summary>
/// Application service that performs semantic search. It validates the request first (so the domain
/// is protected on every path), then orchestrates infrastructure capabilities (embedding generation,
/// repository access, vector similarity) to turn a text query into ranked results. It depends only on
/// Core abstractions — never on concrete implementations.
/// </summary>
public class DocumentSearchService(
    IDomainValidator<SearchRequest> _validator,
    IEmbeddingGenerator _embeddingGenerator,
    IDocumentRepository _repository,
    IVectorSimilarity _vectorSimilarity,
    IIndexingSettings _indexingSettings,
    ILogger<DocumentSearchService> _logger) : IDocumentSearchService
{
    public async Task<Result<IReadOnlyList<SearchResult>>> SearchAsync(
        SearchRequest request,
        IReadOnlyList<string>? allowedLabels,
        CancellationToken cancellationToken = default)
    {
        // 0. Validate the request first. Invalid input is an expected outcome (not an exception):
        //    return a failed Result so the endpoint maps it to 400. This protects the domain on
        //    EVERY path into search, not just the HTTP endpoint.
        var validation = _validator.Validate(request);
        if (validation.IsFailure)
        {
            _logger.LogWarning("Search request rejected by validation.");
            return Result<IReadOnlyList<SearchResult>>.Failure(validation.Errors);
        }

        // 0b. Search needs the embedding model. When indexing is disabled, refuse with a clear error
        //     (mapped to 501) instead of failing later inside the disabled embedding generator.
        if (!_indexingSettings.IsEnabled)
        {
            _logger.LogWarning("Search rejected: indexing is disabled.");
            return Result<IReadOnlyList<SearchResult>>.Failure(new DomainError(
                DomainErrorType.FeatureDisabled,
                "Search is not available because indexing is disabled on this service."));
        }

        // Scope attaches search context to every log in this flow. We log the query LENGTH, not the
        // text itself — the length is enough to debug and avoids logging potentially sensitive input.
        using var scope = _logger.BeginScope(new Dictionary<string, object>
        {
            ["QueryLength"] = request.Query.Length,
            ["TopK"] = request.TopK,
        });

        _logger.LogInformation("Starting semantic search");

        // 1. Turn the query into an embedding vector (the "query:" prefix is applied internally).
        float[] queryVector = await _embeddingGenerator.GenerateForSearchAsync(request.Query, cancellationToken);

        // 2. Load the candidate chunks (optionally restricted to the given document types).
        IReadOnlyList<DocumentChunk> chunks =
            await _repository.GetChunksForSearchAsync(_embeddingGenerator.ModelId, allowedLabels, request.DocumentTypes, cancellationToken);

        // If there is nothing to search, return an empty result (success, not an error).
        if (chunks.Count == 0)
        {
            _logger.LogInformation("Search found no candidate chunks to compare against.");
            return Result<IReadOnlyList<SearchResult>>.Success(Array.Empty<SearchResult>());
        }

        // 3. Get each chunk's stored vector to compare against the query.
        var candidateVectors = new float[chunks.Count][];
        for (int i = 0; i < chunks.Count; i++)
            candidateVectors[i] = chunks[i].Embedding;

        // 4. Rank candidates by cosine similarity and take the top K.
        IReadOnlyList<(int Index, float Score)> matches =
            _vectorSimilarity.FindMostSimilar(queryVector, candidateVectors, request.TopK);

        // 5. Build the flat, ordered results: map each match back to its chunk and its document.
        var results = new List<SearchResult>(matches.Count);
        foreach (var (index, score) in matches)
        {
            DocumentChunk chunk = chunks[index];
            Document? doc = chunk.Document; // navigation loaded by the repository for search

            results.Add(new SearchResult(
                Score: score,
                Content: chunk.Content,
                PageNumber: chunk.PageNumber,
                DocumentId: chunk.DocumentId,
                FileName: doc?.FileName ?? string.Empty,
                Type: doc?.Type ?? DocumentType.Other));
        }

        _logger.LogInformation(
            "Semantic search compared {CandidateCount} chunks and returned {ResultCount} results.",
            chunks.Count, results.Count);

        return Result<IReadOnlyList<SearchResult>>.Success(results);
    }
}
