using WO.RAG.KnowledgeRetrieval.Core.Enums;

namespace WO.RAG.KnowledgeRetrieval.Core.Results;

/// <summary>
/// A single reason an operation failed. Generic across the system: it covers validation
/// errors, "not found", conflicts, and unexpected failures — distinguished by <see cref="Type"/>.
/// </summary>
/// <param name="Type">The category of the failure (drives how higher layers react, e.g., HTTP status).</param>
/// <param name="Message">Human-readable description of the problem.</param>
/// <param name="Field">
/// Optional name of the field this error refers to (e.g., "FileName"). Set for validation errors;
/// null for errors that are not about a specific field (e.g., NotFound).
/// </param>
public record DomainError(DomainErrorType Type, string Message, string? Field = null);
