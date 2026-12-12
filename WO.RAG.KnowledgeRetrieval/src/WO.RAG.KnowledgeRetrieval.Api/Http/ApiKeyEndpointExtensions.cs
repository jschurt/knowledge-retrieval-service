namespace WO.RAG.KnowledgeRetrieval.Api.Http;

/// <summary>
/// Endpoint extension that attaches the API-key check to an endpoint. Usage:
/// app.MapPost("/api/documents/search", ...).RequireApiKey();
/// An endpoint WITHOUT this call is public (no key required) — each endpoint declares its own rule,
/// so there is no global list of open paths.
/// </summary>
public static class ApiKeyEndpointExtensions
{
    public static RouteHandlerBuilder RequireApiKey(this RouteHandlerBuilder builder)
        => builder.AddEndpointFilter<ApiKeyEndpointFilter>();
}
