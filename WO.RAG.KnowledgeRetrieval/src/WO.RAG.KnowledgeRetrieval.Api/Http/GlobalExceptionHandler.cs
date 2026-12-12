using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Http;

namespace WO.RAG.KnowledgeRetrieval.Api.Http;

/// <summary>
/// Catches ANY unhandled exception from any endpoint, logs it ONCE (with stack trace, for
/// debugging), and returns a clean 500 ProblemDetails — never leaking the stack trace to the client.
/// This is the single place unexpected failures are handled; services do not log-and-rethrow.
/// </summary>
public sealed class GlobalExceptionHandler(ILogger<GlobalExceptionHandler> logger) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext,
        Exception exception,
        CancellationToken cancellationToken)
    {
        // A malformed request (bad JSON, missing required form field, ...) is the CLIENT's mistake: the
        // framework signals it with BadHttpRequestException, which carries the right status (400). Answer
        // with that status instead of a misleading 500, and log it as a warning (no stack trace noise).
        if (exception is BadHttpRequestException badRequest)
        {
            logger.LogWarning(
                "Bad request for {Method} {Path}: {Reason} (RequestId {RequestId})",
                httpContext.Request.Method,
                httpContext.Request.Path,
                badRequest.Message,
                httpContext.TraceIdentifier);

            await Results.Problem(
                title: "The request is invalid.",
                detail: badRequest.Message,
                statusCode: badRequest.StatusCode,
                extensions: new Dictionary<string, object?>
                {
                    ["requestId"] = httpContext.TraceIdentifier,
                })
                .ExecuteAsync(httpContext);

            return true;
        }

        // Log once, here, with the full detail. The RequestId ties it to this specific request.
        logger.LogError(
            exception,
            "Unhandled exception for {Method} {Path} (RequestId {RequestId})",
            httpContext.Request.Method,
            httpContext.Request.Path,
            httpContext.TraceIdentifier);

        // Return a clean 500. No stack trace in the body — only a generic message + the RequestId,
        // so a caller can report it and we can correlate it to the logged exception.
        await Results.Problem(
            title: "An unexpected error occurred.",
            statusCode: StatusCodes.Status500InternalServerError,
            extensions: new Dictionary<string, object?>
            {
                ["requestId"] = httpContext.TraceIdentifier,
            })
            .ExecuteAsync(httpContext);

        // true = "I handled it" (stop the pipeline from re-throwing).
        return true;
    }
}
