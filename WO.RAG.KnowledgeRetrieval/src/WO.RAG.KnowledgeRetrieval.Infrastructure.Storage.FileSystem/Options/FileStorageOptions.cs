namespace WO.RAG.KnowledgeRetrieval.Infrastructure.Storage.FileSystem.Options;

/// <summary>
/// Configuration for the file-system storage. Bound from configuration (e.g., appsettings.json)
/// by the API and injected via IOptions. Keeps the storage location out of the code.
/// </summary>
public class FileStorageOptions
{
    /// <summary>
    /// The configuration section name to bind from (e.g., appsettings.json:"FileStorage").
    /// </summary>
    public const string SectionName = "FileStorage";

    /// <summary>
    /// Root directory where document files are stored. Relative storage paths (kept in
    /// Document.StoragePath) are resolved against this base. Created automatically if missing.
    /// </summary>
    public string BasePath { get; set; } = "storage";
}
