using WO.RAG.KnowledgeRetrieval.Core.Results;

namespace WO.RAG.KnowledgeRetrieval.Core.Validation;

/// <summary>
/// Validates instances of type <typeparamref name="T"/> against business rules that do not
/// require external I/O (e.g., required fields, lengths, allowed values). Returns a Result:
/// success when valid, or failure carrying one DomainError per broken rule.
/// Rules that need external state (e.g., checking the database) belong in the service layer,
/// not here, to keep validators free of infrastructure dependencies.
/// </summary>
/// <typeparam name="T">The type this validator can validate.</typeparam>
public interface IDomainValidator<T>
{
    /// <summary>
    /// Validates the given instance.
    /// </summary>
    /// <param name="instance">The object to validate.</param>
    /// <returns>Result.Success() if valid; Result.Failure(errors) otherwise.</returns>
    Result Validate(T instance);
}
