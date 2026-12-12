using Microsoft.AspNetCore.Http;
using WO.RAG.KnowledgeRetrieval.Core.Enums;
using WO.RAG.KnowledgeRetrieval.Core.Results;

namespace WO.RAG.KnowledgeRetrieval.Api.Http;

/// <summary>
/// Converts our domain Result / Result&lt;T> into an HTTP response (IResult), in ONE place, so every
/// endpoint maps outcomes to status codes consistently. Failures become RFC 7807 ProblemDetails;
/// successes return the value directly (200) or a chosen success result.
/// </summary>
public static class ResultHttpExtensions
{
    /// <summary>Maps a Result<T>: on success returns 200 with the value; on failure, a ProblemDetails.</summary>
    public static IResult ToHttpResult<T>(this Result<T> result)
        => result.IsSuccess
            ? Results.Ok(result.Value)
            : ToProblem(result.Errors);

    /// <summary>Maps a non-generic Result: on success returns 204 No Content; on failure, a ProblemDetails.</summary>
    public static IResult ToHttpResult(this Result result)
        => result.IsSuccess
            ? Results.NoContent()
            : ToProblem(result.Errors);

    /// <summary>
    /// Builds a ProblemDetails response from the errors. The status code is derived from the FIRST
    /// error's type (Validation → 400, NotFound → 404, Conflict → 409, Failure → 500).
    /// </summary>
    private static IResult ToProblem(IReadOnlyList<DomainError> errors)
    {
        DomainError first = errors[0];

        int status = first.Type switch
        {
            DomainErrorType.Validation => StatusCodes.Status400BadRequest,
            DomainErrorType.NotFound => StatusCodes.Status404NotFound,
            DomainErrorType.Conflict => StatusCodes.Status409Conflict,
            DomainErrorType.FeatureDisabled => StatusCodes.Status501NotImplemented,
            _ => StatusCodes.Status500InternalServerError,   // Failure and anything unmapped
        };

        // The 'errors' extension exposes ALL messages (useful when several validation rules failed),
        // so the client sees every problem, not just the first.
        return Results.Problem(
            detail: first.Message,
            statusCode: status,
            extensions: new Dictionary<string, object?>
            {
                ["errors"] = errors.Select(e => new { field = e.Field, message = e.Message, type = e.Type.ToString() }),
            });
    }
}
