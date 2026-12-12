using FluentValidation;
using WO.RAG.KnowledgeRetrieval.Core.DTOs.Requests;

namespace WO.RAG.KnowledgeRetrieval.Application.Validation;

/// <summary>
/// FluentValidation rules for a semantic search request. Guards against meaningless or abusive input
/// (empty/oversized query, non-positive or excessive TopK, invalid document-type filter). Callers of
/// the domain depend on IDomainValidator<T>, not on FluentValidation directly.
/// </summary>
public class SearchRequestValidator : AbstractValidator<SearchRequest>
{
    private const int MaxQueryLength = 1000;
    private const int MaxTopK = 50;

    public SearchRequestValidator()
    {
        RuleFor(x => x.Query)
            .NotEmpty()
                .WithMessage("Query is required.")
            .MaximumLength(MaxQueryLength)
                .WithMessage($"Query must not exceed {MaxQueryLength} characters.");

        RuleFor(x => x.TopK)
            .GreaterThan(0)
                .WithMessage("TopK must be greater than 0.")
            .LessThanOrEqualTo(MaxTopK)
                .WithMessage($"TopK must not exceed {MaxTopK}.");

        // Only validate the filter items when a filter was actually provided.
        RuleForEach(x => x.DocumentTypes)
            .IsInEnum()
                .WithMessage("DocumentTypes must contain only valid document types.")
            .When(x => x.DocumentTypes is not null);
    }
}
