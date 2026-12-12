namespace WO.RAG.KnowledgeRetrieval.Core.Enums;

/// <summary>
/// Classifies the kind of failure an operation produced, so higher layers (e.g., the API)
/// can map it to the right response (Validation → 400, NotFound → 404, Conflict → 409).
/// </summary>
public enum DomainErrorType
{
    /// <summary>The input failed a business/validation rule.</summary>
    Validation = 0,

    /// <summary>A required resource was not found.</summary>
    NotFound = 1,

    /// <summary>The operation conflicts with the current state (e.g., a duplicate).</summary>
    Conflict = 2,

    /// <summary>An unexpected failure that is not one of the above.</summary>
    Failure = 3,

    /// <summary>
    /// The request is valid, but this service instance does not offer the requested capability
    /// (for example, indexing or search while indexing is disabled). Mapped to HTTP 501.
    /// </summary>
    FeatureDisabled = 4,
}
