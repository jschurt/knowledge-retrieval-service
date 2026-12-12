using FluentValidation;
using WO.RAG.KnowledgeRetrieval.Core.DTOs.Requests;
using WO.RAG.KnowledgeRetrieval.Core.Helpers;

namespace WO.RAG.KnowledgeRetrieval.Application.Validation;

/// <summary>
/// FluentValidation rules for a partial document update. Only the fields that are present are checked;
/// the limits match the ones used on upload.
/// </summary>
public class DocumentUpdateRequestValidator : AbstractValidator<DocumentUpdateRequest>
{
    private const int MaxDescriptionLength = 1000;

    public DocumentUpdateRequestValidator()
    {
        RuleFor(x => x.Description)
            .MaximumLength(MaxDescriptionLength)
                .WithMessage($"Description must not exceed {MaxDescriptionLength} characters.")
            .When(x => x.Description is not null);

        // A null type means "unchanged" and passes; a value must be a defined document type.
        RuleFor(x => x.Type)
            .IsInEnum()
                .WithMessage("Type must be a valid document type.");

        // Validated AFTER normalization (" Staff " and "staff" are the same label). An empty list is valid:
        // it means "remove every label".
        RuleFor(x => LabelNormalizer.NormalizeAll(x.VisibilityLabels))
            .Must(labels => labels.Count <= LabelNormalizer.MaxLabelsPerDocument)
                .WithMessage($"A document can have at most {LabelNormalizer.MaxLabelsPerDocument} visibility labels.")
            .Must(labels => labels.All(l => l.Length <= LabelNormalizer.MaxLabelLength))
                .WithMessage($"Each visibility label must not exceed {LabelNormalizer.MaxLabelLength} characters.")
            .OverridePropertyName(nameof(DocumentUpdateRequest.VisibilityLabels));
    }
}
