using WO.RAG.KnowledgeRetrieval.Api.Http;
using WO.RAG.KnowledgeRetrieval.Core.DTOs.Responses;
using WO.RAG.KnowledgeRetrieval.Core.Interfaces.Infrastructure;

namespace WO.RAG.KnowledgeRetrieval.Api.Endpoints;

/// <summary>
/// Endpoint that reports which optional capabilities this service instance offers (for example,
/// whether indexing is enabled), so clients can adapt their UI. Requires the API key.
/// </summary>
public static class CapabilitiesEndpoints
{

    public static IEndpointRouteBuilder MapCapabilitiesEndpoints(this IEndpointRouteBuilder app)
    {


        // GET /api/capabilities: no Result wrapper, because it cannot fail by business rule (it only
        // reports the current configuration). It asks IIndexingSettings, the same single source the
        // application services use, so this endpoint can never disagree with what the operations do.
        // IsEnabled is a plain bool, so the response carries a real JSON boolean, never a string.
        app.MapGet("/api/capabilities", (IIndexingSettings indexingSettings) =>
                Results.Ok(new ServiceCapabilitiesResult(IndexingEnabled: indexingSettings.IsEnabled)))
            .WithName("GetCapabilities")
            .WithTags("Capabilities")
            .WithSummary("Get the optional capabilities this service instance currently offers.")
            .RequireApiKey();

        return app;
    }
}
