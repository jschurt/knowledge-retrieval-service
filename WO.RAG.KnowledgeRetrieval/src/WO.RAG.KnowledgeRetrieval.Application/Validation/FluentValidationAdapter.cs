using FluentValidation;
using WO.RAG.KnowledgeRetrieval.Core.Enums;
using WO.RAG.KnowledgeRetrieval.Core.Results;
using WO.RAG.KnowledgeRetrieval.Core.Validation;

namespace WO.RAG.KnowledgeRetrieval.Application.Validation;

/// <summary>
/// Bridges FluentValidation to our own IDomainValidator&lt;T> contract. It runs a FluentValidation
/// validator and translates its result into our Result / DomainError types, so the rest of the
/// application depends only on the domain abstraction — never on FluentValidation directly.
/// Generic, so a single adapter works for any validated type.
/// </summary>
/// <typeparam name="T">The type being validated.</typeparam>
public class FluentValidationAdapter<T>(IValidator<T> _fluentValidator) : IDomainValidator<T>
{
    public Result Validate(T instance)
    {
        var fluentResult = _fluentValidator.Validate(instance);

        if (fluentResult.IsValid)
            return Result.Success();

        var errors = fluentResult.Errors
            .Select(failure => new DomainError(
                Type: DomainErrorType.Validation,
                Message: failure.ErrorMessage,
                Field: failure.PropertyName))
            .ToList();

        return Result.Failure(errors);
    }
}
