using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Microsoft.ML.OnnxRuntime;
using Microsoft.ML.OnnxRuntime.Tensors;
using Microsoft.ML.Tokenizers;
using WO.RAG.KnowledgeRetrieval.Core.Interfaces.Infrastructure;
using WO.RAG.KnowledgeRetrieval.Infrastructure.Embeddings.Onnx.Bert.Options;

namespace WO.RAG.KnowledgeRetrieval.Infrastructure.Embeddings.Onnx.Bert;

/// <summary>
/// Generates embeddings locally with an ONNX model (bge-small-en-v1.5) via ONNX Runtime, tokenizing
/// with a BERT WordPiece tokenizer. The tokenizer and the inference session are expensive to build,
/// so they are created ONCE here and reused; this class is meant to be a singleton. ONNX Runtime's
/// Run() is thread-safe, so one shared session can serve concurrent requests.
/// Holds native resources (the session), hence IDisposable.
/// </summary>
public sealed class OnnxEmbeddingGenerator : IEmbeddingGenerator, IDisposable
{
    private readonly EmbeddingOptions _options;
    private readonly ILogger<OnnxEmbeddingGenerator> _logger;
    private readonly BertTokenizer _tokenizer;
    private readonly InferenceSession _session;

    public OnnxEmbeddingGenerator(
        IOptions<EmbeddingOptions> options,
        ILogger<OnnxEmbeddingGenerator> logger)
    {
        _options = options.Value;
        _logger = logger;

        // Resolve the configured paths against the APP folder (AppContext.BaseDirectory), not the
        // process working directory. The model travels with the app (copied into the output by the
        // .csproj), so anchoring here makes paths resolve the same in dev and in production.
        // Note: Path.Combine returns the second argument unchanged if it is already absolute, so an
        // absolute path in configuration (e.g., a network share) still works and is NOT altered.
        string vocabPath = Path.Combine(AppContext.BaseDirectory, _options.VocabPath);
        string modelPath = Path.Combine(AppContext.BaseDirectory, _options.ModelPath);

        // Build the tokenizer once: reads vocab.txt and builds the in-memory token->id map.
        _tokenizer = BertTokenizer.Create(vocabPath);

        // Load the ONNX model once: the session holds the model weights in native memory.
        // The external weights file (.onnx_data) is found next to the .onnx by the name the graph
        // references — so we only pass the .onnx path.
        _session = new InferenceSession(modelPath);

        _logger.LogInformation(
            "Embedding model loaded from {ModelPath} (vocab {VocabPath})",
            modelPath, vocabPath);

        // Warm up + validate dimensions once, at construction (this is a singleton, built once).
        Warmup();

    }

    /// <inheritdoc />
    public string ModelId => _options.ModelId;

    public Task<IReadOnlyList<float[]>> GenerateForIndexingAsync(
        IReadOnlyList<string> texts,
        CancellationToken cancellationToken = default)
    {
        // Indexed passages get NO prefix (only search queries do). One model call per text (Option A).
        var embeddings = new List<float[]>(texts.Count);
        foreach (string text in texts)
        {
            cancellationToken.ThrowIfCancellationRequested();
            embeddings.Add(Embed(text));
        }

        return Task.FromResult<IReadOnlyList<float[]>>(embeddings);
    }

    public Task<float[]> GenerateForSearchAsync(
        string query,
        CancellationToken cancellationToken = default)
    {
        // A search query gets the bge query prefix (indexed passages do NOT — see GenerateForIndexingAsync).
        string prefixedQuery = _options.QueryPrefix + query;
        float[] embedding = Embed(prefixedQuery);
        return Task.FromResult(embedding);
    }

    public void Dispose()
    {
        _session.Dispose();
    }

    /// <summary>
    /// Tokenizes a single text into the three parallel inputs a BERT model expects.
    /// Since we run one text per model call (no batching), there is no padding: the attention mask
    /// is all 1s (every token is real) and token_type_ids is all 0s (a single sentence).
    /// The tokenizer adds [CLS]/[SEP] and truncates to MaxTokens.
    /// </summary>
    private (long[] InputIds, long[] AttentionMask, long[] TokenTypeIds) Tokenize(string text)
    {
        // input_ids: token ids, wrapped with [CLS]/[SEP] and truncated to the model's limit.
        // EncodeToIds returns int; the ONNX BERT model expects int64, so we widen to long.
        IReadOnlyList<int> ids = _tokenizer.EncodeToIds(
            text,
            maxTokenCount: _options.MaxTokens,
            out _,   // normalizedText — not needed
            out _);  // charsConsumed — not needed

        int length = ids.Count;

        var inputIds = new long[length];
        var attentionMask = new long[length];
        var tokenTypeIds = new long[length];

        for (int i = 0; i < length; i++)
        {
            inputIds[i] = ids[i];   // the token id
            attentionMask[i] = 1;   // 1 = real token (no padding in one-at-a-time mode)
            tokenTypeIds[i] = 0;    // 0 = single sentence
        }

        return (inputIds, attentionMask, tokenTypeIds);
    }

    /// <summary>
    /// Runs the model on a single text and returns its embedding (a 384-float vector).
    /// The model already applies CLS pooling and L2 normalization internally (verified), so its
    /// "sentence_embedding" output is the final vector — we read it directly, no post-processing.
    /// </summary>
    private float[] Embed(string text)
    {
        // 1) text -> the three parallel input arrays (input_ids, attention_mask, token_type_ids).
        var (inputIds, attentionMask, tokenTypeIds) = Tokenize(text);
        int length = inputIds.Length;

        // 2) Wrap each array as a [1, length] tensor: 1 text (batch = 1) x 'length' tokens.
        var shape = new[] { 1, length };
        var inputIdsTensor = new DenseTensor<long>(inputIds, shape);
        var attentionMaskTensor = new DenseTensor<long>(attentionMask, shape);
        var tokenTypeIdsTensor = new DenseTensor<long>(tokenTypeIds, shape);

        // 3) Name each input exactly as the model's graph declares them (verified by inspection).
        var inputs = new List<NamedOnnxValue>
        {
            NamedOnnxValue.CreateFromTensor("input_ids", inputIdsTensor),
            NamedOnnxValue.CreateFromTensor("attention_mask", attentionMaskTensor),
            NamedOnnxValue.CreateFromTensor("token_type_ids", tokenTypeIdsTensor),
        };

        // 4) Run the model inside a using block so the native results are released at the block's end.
        using (var results = _session.Run(inputs))
        {
            // 5) Read the "sentence_embedding" output: already CLS-pooled and L2-normalized.
            return results
                .First(r => r.Name == "sentence_embedding")
                .AsEnumerable<float>()
                .ToArray();
        }
    }


    /// <summary>
    /// Runs one inference at startup to (1) pay the first-call initialization cost now instead of on
    /// the first real request, and (2) validate that the model's output dimension matches the
    /// configured Dimensions — failing fast if config and model disagree.
    /// </summary>
    private void Warmup()
    {
        float[] probe = Embed("warmup");

        if (probe.Length != _options.Dimensions)
        {
            throw new InvalidOperationException(
                $"Embedding dimension mismatch: model produced {probe.Length}, " +
                $"but configuration expects {_options.Dimensions}. Check the model and Embedding:Dimensions.");
        }

        _logger.LogInformation(
            "Embedding model warmed up: dimension {Dimensions} confirmed.",
            _options.Dimensions);
    }


}
