namespace WO.RAG.KnowledgeRetrieval.Api.Options;

/// <summary>
/// Options for document upload. Bound from the "Upload" configuration section.
/// </summary>
public sealed class UploadOptions
{
    public const string SectionName = "Upload";

    /// <summary>
    /// Maximum allowed size, in bytes, for an uploaded file. Requests with a larger file are
    /// rejected with 400. Default: 50 MB.
    /// </summary>
    public long MaxFileSizeBytes { get; set; } = 50 * 1024 * 1024;
}
