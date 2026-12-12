namespace WO.RAG.KnowledgeRetrieval.Api.Endpoints;

/// <summary>
/// Liveness health check. A PUBLIC endpoint (no API key) that reports the service is up and
/// responding. It does NOT check dependencies (database, model) — that would be a deeper
/// "readiness" check, a possible future upgrade via AddHealthChecks().
/// </summary>
public static class HealthEndpoints
{
    public static IEndpointRouteBuilder MapHealthEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapGet("/health", () => Results.Ok(new { status = "healthy" }))
            .WithName("HealthCheck")
            .WithTags("Health")
            .WithSummary("Liveness check (public).");

        return app;
    }
}
