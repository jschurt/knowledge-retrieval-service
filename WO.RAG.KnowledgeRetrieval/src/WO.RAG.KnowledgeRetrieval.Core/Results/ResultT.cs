using WO.RAG.KnowledgeRetrieval.Core.Enums;

namespace WO.RAG.KnowledgeRetrieval.Core.Results;

/// <summary>
/// Represents the outcome of an operation that returns a value of type <typeparamref name="T"/>:
/// either success (carrying the value) or failure (carrying errors). Extends the non-generic
/// Result by adding the produced value, available only when the operation succeeded.
/// </summary>
/// <typeparam name="T">The type of the value produced on success.</typeparam>
public class Result<T> : Result
{
    private readonly T? _value;

    /// <summary>
    /// The value produced by a successful operation.
    /// Accessing it on a failed result throws, because there is no value in that case.
    /// </summary>
    public T Value => IsSuccess
        ? _value!
        : throw new InvalidOperationException("Cannot access the value of a failed result.");

    /// <summary>
    /// Protected constructor. Delegates success/error consistency to the base Result,
    /// and stores the value (only meaningful when successful).
    /// </summary>
    protected internal Result(bool isSuccess, T? value, IReadOnlyList<DomainError> errors)
        : base(isSuccess, errors)
    {
        _value = value;
    }

    //== Factory Methods ======================================================

    /// <summary>Creates a successful result carrying the produced value.</summary>
    public static Result<T> Success(T value) => new Result<T>(true, value, Array.Empty<DomainError>());

    /// <summary>Creates a failed result with a single error (no value).</summary>
    public static new Result<T> Failure(DomainError error) => new Result<T>(false, default, new[] { error });

    /// <summary>Creates a failed result with multiple errors (no value).</summary>
    public static new Result<T> Failure(IReadOnlyList<DomainError> errors) => new Result<T>(false, default, errors);

}
