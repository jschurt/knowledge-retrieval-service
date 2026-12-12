namespace WO.RAG.KnowledgeRetrieval.Infrastructure.Embeddings.Onnx.Bert.Options;

/// <summary>
/// Configuration for the ONNX embedding generator (bge-small-en-v1.5). Bound from configuration
/// (e.g., appsettings.json) by the API and injected via IOptions. Keeps model file locations and
/// model-specific parameters out of the code, so the model can be swapped/relocated without a rebuild.
/// </summary>
public class EmbeddingOptions
{
    /// <summary>
    /// The configuration section name to bind from (e.g., appsettings.json:"Embedding").
    /// </summary>
    public const string SectionName = "Embedding";

    /// <summary>
    /// Path to the ONNX model graph file (e.g., "models/bge-small-en-v1.5/onnx/model_quantized.onnx").
    /// Loaded by ONNX Runtime. The external weights file (.onnx_data) must sit next to it, with the
    /// exact name the graph references — so only this path is configured, not the weights path.
    /// </summary>
    public string ModelPath { get; set; } = string.Empty;

    /// <summary>
    /// Path to the tokenizer vocabulary file (e.g., "models/bge-small-en-v1.5/vocab.txt").
    /// Read once to build the WordPiece token-to-id map used by the BERT tokenizer.
    /// </summary>
    public string VocabPath { get; set; } = string.Empty;

    /// <summary>
    /// Stable identifier of the embedding model AND variant (e.g., "bge-small-en-v1.5-int8"). It is stored
    /// with every indexed document, so vectors produced by a different model are never compared with the
    /// current ones. Change it whenever the model files or the quantization change.
    /// </summary>
    public string ModelId { get; set; } = string.Empty;

    /// <summary>
    /// Dimensionality of the output embedding vector (bge-small-en-v1.5 = 384).
    /// Must match the vector length the model produces and what DocumentChunk.Embedding stores.
    /// Kept configurable so swapping models updates one place; validated against reality at startup.
    /// </summary>
    public int Dimensions { get; set; } = 384;

    /// <summary>
    /// Maximum number of tokens the model accepts per input (bge-small-en-v1.5 = 512).
    /// Longer inputs must be truncated to this length before inference; going over would error
    /// or be silently ignored by the model. Our chunker targets fewer tokens, leaving headroom.
    /// </summary>
    public int MaxTokens { get; set; } = 512;

    /// <summary>
    /// Instruction prefix the bge model expects on SEARCH queries only (not on indexed passages).
    /// Prepended internally by GenerateForSearchAsync; never persisted. Indexing uses no prefix.
    /// Confirmed verbatim from the official BAAI/bge-small-en-v1.5 model card: the instruction is
    /// added to the query when retrieving passages, and NEVER to the passages themselves.
    /// </summary>
    public string QueryPrefix { get; set; } = "Represent this sentence for searching relevant passages: ";

}
