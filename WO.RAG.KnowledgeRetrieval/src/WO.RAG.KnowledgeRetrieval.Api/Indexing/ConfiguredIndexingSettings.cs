using Microsoft.Extensions.Options;
using WO.RAG.KnowledgeRetrieval.Api.Options;
using WO.RAG.KnowledgeRetrieval.Core.Interfaces.Infrastructure;

namespace WO.RAG.KnowledgeRetrieval.Api.Indexing;

/// <summary>
/// Exposes the Indexing:Enabled configuration value to the application layer through the Core
/// abstraction, so the application never reads configuration itself. A missing value counts as
/// disabled here, but the startup validation already rejects a missing value.
/// </summary>
public sealed class ConfiguredIndexingSettings(IOptions<IndexingOptions> options) : IIndexingSettings
{
    public bool IsEnabled => options.Value.Enabled == true;
}
