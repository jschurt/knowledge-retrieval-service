using FluentValidation;
using Microsoft.Extensions.DependencyInjection;
using WO.RAG.KnowledgeRetrieval.Application.Similarity;
using WO.RAG.KnowledgeRetrieval.Application.UseCases;
using WO.RAG.KnowledgeRetrieval.Application.Validation;
using WO.RAG.KnowledgeRetrieval.Core.DTOs.Requests;
using WO.RAG.KnowledgeRetrieval.Core.Interfaces.Infrastructure;
using WO.RAG.KnowledgeRetrieval.Core.Interfaces.Services;
using WO.RAG.KnowledgeRetrieval.Core.Validation;

namespace WO.RAG.KnowledgeRetrieval.Application.DependencyInjection;

/// <summary>
/// Registers the application layer: the use-case services, the document processor, and the
/// validation chain (our IDomainValidator abstraction backed by FluentValidation). Kept here so the
/// application layer owns its own DI wiring.
/// </summary>
public static class ApplicationServiceCollectionExtensions
{
    public static IServiceCollection AddApplicationServices(this IServiceCollection services)
    {
        // Use-case services. SCOPED because they touch the DbContext (via repository/unit of work).
        services.AddScoped<IDocumentSearchService, DocumentSearchService>();
        services.AddScoped<IDocumentIngestionService, DocumentIngestionService>();
        services.AddScoped<IDocumentManagementService, DocumentManagementService>();

        // The document processor: stateless orchestrator (extract -> clean -> chunk -> embed).
        // Its heavy dependency (IEmbeddingGenerator) is a singleton; the processor holds no state.
        services.AddSingleton<IDocumentProcessor, DocumentProcessor>();

        // Vector similarity: stateless math (dot product on normalized vectors), independent of any
        // embedding model or runtime. It lives in the application layer (not in an embeddings
        // project) so it is available whether indexing is enabled or not.
        services.AddSingleton<IVectorSimilarity, VectorSimilarity>();

        // Validation chain (three links):
        // 1) Our domain abstraction resolves to the generic FluentValidation adapter (OPEN GENERIC):
        //    any IDomainValidator<T> -> FluentValidationAdapter<T>.
        services.AddScoped(typeof(IDomainValidator<>), typeof(FluentValidationAdapter<>));
        
        // 2) The adapter needs FluentValidation's IValidator<DocumentUploadRequest>, provided by our
        //    concrete rules class.
        services.AddScoped<IValidator<DocumentUploadRequest>, DocumentUploadRequestValidator>();

        //    ...and IValidator<SearchRequest> for the search endpoint, same open-generic adapter.
        services.AddScoped<IValidator<SearchRequest>, SearchRequestValidator>();
        
        //    ...and IValidator<DocumentUpdateRequest> for the PATCH endpoint.
        services.AddScoped<IValidator<DocumentUpdateRequest>, DocumentUpdateRequestValidator>();

        return services;
    }
}
