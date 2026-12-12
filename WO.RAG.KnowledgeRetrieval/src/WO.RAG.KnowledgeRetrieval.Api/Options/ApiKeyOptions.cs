namespace WO.RAG.KnowledgeRetrieval.Api.Options;

/// <summary>
/// Configuration for API-key authentication. The key protects server-to-server endpoints (e.g., the
/// MCP tool calling search). Bound from the "ApiKey" configuration section.
/// </summary>
public class ApiKeyOptions
{
    public const string SectionName = "ApiKey";

    /// <summary>The header the caller must send the key in.</summary>
    public string HeaderName { get; set; } = "X-Api-Key";

    /// <summary>The expected key value. Required — the app fails fast at startup if missing.</summary>
    public string Key { get; set; } = string.Empty;
}
