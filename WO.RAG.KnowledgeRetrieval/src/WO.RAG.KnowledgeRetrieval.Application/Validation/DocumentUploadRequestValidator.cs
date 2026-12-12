using FluentValidation;
using WO.RAG.KnowledgeRetrieval.Core.DTOs.Requests;
using WO.RAG.KnowledgeRetrieval.Core.Helpers;

namespace WO.RAG.KnowledgeRetrieval.Application.Validation;

/// <summary>
/// FluentValidation rules for a document upload request. These are the business rules that do
/// not require external I/O. This class is an implementation detail of validation — callers of
/// the domain depend on IDomainValidator&lt;T>, not on FluentValidation directly.
/// </summary>
public class DocumentUploadRequestValidator : AbstractValidator<DocumentUploadRequest>
{
    private const int MaxFileNameLength = 255;
    private const int MaxDescriptionLength = 1000;
    private static readonly string[] invalidExtensions = [".exe", ".dll", ".bat", ".cmd", ".com", ".msi", ".scr", ".ps1",
                                      ".vbs", ".js", ".jar", ".sh", ".lnk", ".hta", ".cpl", ".reg", ".wsf"];


    public DocumentUploadRequestValidator()
    {

        RuleFor(x => x.FileName)
            .NotEmpty()
                .WithMessage("FileName is required.")
            .MaximumLength(MaxFileNameLength)
                .WithMessage($"FileName must not exceed {MaxFileNameLength} characters.")
            .Must(fileName => !invalidExtensions.Contains(Path.GetExtension(fileName)?.ToLowerInvariant()))
                .WithMessage($"File type not valid.");

        RuleFor(x => x.Type)
            .IsInEnum()
                .WithMessage("Type must be a valid document type.");

        RuleFor(x => x.Description)
            .MaximumLength(MaxDescriptionLength)
                .WithMessage($"Description must not exceed {MaxDescriptionLength} characters.")
            .When(x => x.Description is not null);

        // Visibility labels: validated AFTER normalization, because " Staff " and "staff" are the same
        // label. Empty labels are not an error: normalization simply drops them.
        RuleFor(x => LabelNormalizer.NormalizeAll(x.VisibilityLabels))
            .Must(labels => labels.Count <= LabelNormalizer.MaxLabelsPerDocument)
                .WithMessage($"A document can have at most {LabelNormalizer.MaxLabelsPerDocument} visibility labels.")
            .Must(labels => labels.All(l => l.Length <= LabelNormalizer.MaxLabelLength))
                .WithMessage($"Each visibility label must not exceed {LabelNormalizer.MaxLabelLength} characters.")
            .OverridePropertyName(nameof(DocumentUploadRequest.VisibilityLabels));

    }
}
