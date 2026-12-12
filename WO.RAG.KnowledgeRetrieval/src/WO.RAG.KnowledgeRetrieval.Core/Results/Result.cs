namespace WO.RAG.KnowledgeRetrieval.Core.Results;

/// <summary>
/// Represents the outcome of an operation that returns no value: either success, or failure
/// with one or more errors. Callers must check IsSuccess before assuming the operation worked.
/// </summary>
public class Result
{

    /// <summary>
    /// Protected constructor. Enforces consistency: a success must have no errors,
    /// and a failure must have at least one error. Instances are created through the
    /// Success/Failure factory methods, not directly.
    /// </summary>
    protected Result(bool isSuccess, IReadOnlyList<DomainError> errors)
    {
        if (isSuccess && errors.Count > 0)
            throw new InvalidOperationException("A successful result cannot contain errors.");

        if (!isSuccess && errors.Count == 0)
            throw new InvalidOperationException("A failed result must contain at least one error.");

        IsSuccess = isSuccess;
        Errors = errors;
    }

    /// <summary>True if the operation succeeded.</summary>
    public bool IsSuccess { get; }

    /// <summary>True if the operation failed (convenience: the opposite of IsSuccess).</summary>
    public bool IsFailure => !IsSuccess;

    /// <summary>The errors describing why the operation failed. Empty when successful.</summary>
    public IReadOnlyList<DomainError> Errors { get; }

    //== Factory Methods ======================================================

    /// <summary>Creates a successful result (no errors).</summary>
    public static Result Success() => new Result(true, Array.Empty<DomainError>());

    /// <summary>Creates a failed result with a single error.</summary>
    public static Result Failure(DomainError error) => new Result(false, new[] { error });

    /// <summary>Creates a failed result with multiple errors.</summary>
    public static Result Failure(IReadOnlyList<DomainError> errors) => new Result(false, errors);


}
