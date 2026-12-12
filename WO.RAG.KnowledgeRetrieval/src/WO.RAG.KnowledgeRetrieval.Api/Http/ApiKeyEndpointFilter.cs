using Microsoft.Extensions.Options;
using WO.RAG.KnowledgeRetrieval.Api.Options;

namespace WO.RAG.KnowledgeRetrieval.Api.Http;

/// <summary>
/// An endpoint filter that requires a valid API key in the configured header. Attached to specific
/// endpoints via the RequireApiKey() extension — so each endpoint declares its own requirement,
/// instead of a global middleware with a hardcoded list of open paths.
/// NOTE: API keys are unsuitable for browser callers (the key would be exposed in front-end code);
/// browser-facing endpoints should rely on user authentication instead (deferred; see decisions.md).
/// </summary>
public sealed class ApiKeyEndpointFilter(IOptions<ApiKeyOptions> options) : IEndpointFilter
{
    private readonly ApiKeyOptions _options = options.Value;

    public async ValueTask<object?> InvokeAsync(EndpointFilterInvocationContext context, EndpointFilterDelegate next)
    {
        string? provided = context.HttpContext.Request.Headers[_options.HeaderName];

        if (string.IsNullOrEmpty(provided) || provided != _options.Key)
        {
            // Barred here: return 401 and do NOT call next(), so the endpoint handler never runs.
            return Results.Problem(
                title: "Missing or invalid API key.",
                statusCode: StatusCodes.Status401Unauthorized);
        }

        // Key OK — continue to the endpoint handler (or the next filter).
        return await next(context);
    }
}
