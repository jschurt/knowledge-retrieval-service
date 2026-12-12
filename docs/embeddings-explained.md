# How the embedding generator works (from scratch)

This document explains, in plain terms, every concept involved in turning a piece of text into an
embedding vector using a local ONNX model (bge-small-en-v1.5) in .NET. It exists so the code in
`Infrastructure.Embeddings` is understandable without prior ML background.

> Conversation is in Portuguese; this doc and all code are in English (team convention).

> Base concepts referenced here have their own files in [concepts/](concepts/README.md):
> [ONNX & runtime](concepts/onnx-and-runtime.md), [tokenization](concepts/tokenization.md),
> [pooling](concepts/pooling.md), [L2 normalization & cosine](concepts/l2-normalization-cosine.md),
> [Dictionary & hashing](concepts/dictionary-and-hashing.md), [IDisposable](concepts/idisposable.md),
> [DI & lifetimes](concepts/dependency-injection-lifetimes.md). This doc focuses on how OUR pipeline
> ties them together.

---

## 1. The big picture: text in, vector out

```
"install the compressor"
        │
        ▼  [ TOKENIZER ]  text -> numbers the model understands
   input_ids: [101, 19081, 1996, 17953, 2953, 102]
   attention_mask: [1, 1, 1, 1, 1, 1]
   token_type_ids: [0, 0, 0, 0, 0, 0]
        │
        ▼  [ ONNX RUNTIME runs the BERT model ]
   last_hidden_state: one 384-number vector PER token  (shape: tokens x 384)
        │
        ▼  [ POOLING ]  reduce many token vectors to ONE sentence vector
   pooled: [384 numbers]
        │
        ▼  [ L2 NORMALIZATION ]  scale the vector to length 1
   embedding: [384 numbers, length = 1]   <-- this is what we store / compare
```

Every concept below is one of those arrows.

---

## 2. ONNX and ONNX Runtime

- A neural network is a big pile of math operations plus millions of trained numbers ("weights").
- It was trained in Python (PyTorch). **ONNX** is a portable file format that "freezes" the network
  so it can run anywhere, without Python. Think of it as "the PDF of neural networks".
- **ONNX Runtime** (`Microsoft.ML.OnnxRuntime`) is the engine that loads the `.onnx` file and runs it
  on the CPU. It loads the weights into memory once, then you can run inputs through it many times.
- Our model ships as two files: `model_quantized.onnx` (the graph = which operations) and
  `model_quantized.onnx_data` (the weights). The graph references the weights file by name; both must
  sit together.

### Quantization (why our files are small)
The weights are stored as int8 (8-bit integers) instead of float32 (32-bit). This makes the model ~4x
smaller and a bit faster on CPU, at a small, usually negligible loss of precision. We can switch to
full precision later by swapping files + the configured path; no code change.

---

## 3. Tokens and the tokenizer

A neural network only does math with numbers. It does not understand letters. So text must first be
turned into numbers. That is tokenization.

- A **token** is a piece of text: often a word or part of a word.
- The **tokenizer** splits text into tokens, then maps each token to its integer **id** using a fixed
  dictionary, the `vocab.txt` (30,522 entries for this model). The id is the token's line position
  (0-based) in that file.
- This model uses a **BERT WordPiece** tokenizer (confirmed in `tokenizer_config.json`:
  `"tokenizer_class": "BertTokenizer"`). WordPiece splits rare words into known sub-pieces; a `##`
  prefix means "this continues the previous piece". Example: `compressor -> compress + ##or`.
- `do_lower_case: true` -> the tokenizer lowercases text first, so "COMPRESSOR" == "compressor".

### Why the tokenizer must match the model
The tokenizer and model are a matched pair. Using a different vocab would map words to different ids,
and the model would receive numbers meaning something else -> garbage embeddings, with no error. That
is why we downloaded `vocab.txt` from the same repo as the model.

### The vocab lookup is O(1) (hashing)
The tokenizer reads `vocab.txt` once and builds an in-memory hash map (`token -> id`), so looking up a
token is instant, regardless of vocab size. It does not scan the file per token. (A hash map computes
where an item lives instead of searching for it. Collisions are handled by a short list per bucket.)

---

## 4. The three inputs a BERT model expects

The ONNX BERT model does not take raw text; it takes three parallel integer arrays (per input text):

1. **input_ids** — the token ids from the tokenizer, wrapped with special tokens:
   `[CLS]` (id 101) at the start and `[SEP]` (id 102) at the end. `[CLS]` = "classification" token;
   its output vector is used as the sentence summary (see pooling). `[SEP]` = separator/end marker.
   Example: `install the compressor` -> `[101, 19081, 1996, 17953, 2953, 102]`.

2. **attention_mask** — a 0/1 array the same length as input_ids. `1` = "a real token, pay attention";
   `0` = "padding, ignore". Needed because, to run several texts of different lengths together (a
   batch), shorter ones are padded with `[PAD]` (id 0) so all rows have equal length. The mask tells
   the model which positions are padding so it does not treat padding as content.

3. **token_type_ids** — a 0/1 array marking which sentence a token belongs to (BERT can take two
   sentences at once, e.g., question + answer). We only ever pass ONE sentence, so this is all zeros.
   We still must provide it because the model's graph declares it as an input.

The BertTokenizer from `Microsoft.ML.Tokenizers` produces these for us.

---

## 5. Padding and batching

- We embed many chunks at once (a batch) for efficiency: one model call for N texts beats N calls.
- But a tensor (the numeric block fed to the model) must be rectangular: every row the same length.
- So all texts in a batch are padded with `[PAD]` up to the longest one's length (capped at MaxTokens
  = 512). The attention_mask then marks the padding as 0 so it does not affect the result.
- Truncation: if a text exceeds 512 tokens, it is cut to 512. Our chunks target 384 tokens, so
  indexing rarely truncates; a very long search query might, which is acceptable.

---

## 6. Running the model -> two outputs

When ONNX Runtime runs the model, we inspected its actual outputs (via InferenceSession metadata) and
found TWO:
- **last_hidden_state** — shape `[batch, tokens, 384]`: one 384-vector PER token (the raw grid). This
  is NOT yet a single embedding.
- **sentence_embedding** — shape `[batch, 384]`: ONE 384-vector per text — the model ALREADY reduced
  the per-token grid to a single sentence vector.

So this particular model does the pooling for us and exposes the result as `sentence_embedding`.

## 7. Pooling (what sentence_embedding did for us)

Reducing the `tokens x 384` grid to a single 384 vector is "pooling". Strategies: CLS (take the
`[CLS]` token's row), mean (average all real tokens), max. bge-small-en-v1.5 uses **CLS pooling**
(confirmed from the model's `1_Pooling/config.json`: `pooling_mode_cls_token: true`).

We VERIFIED empirically that `sentence_embedding` is exactly CLS pooling: running the model on a real
sentence, `cosine(sentence_embedding, last_hidden_state[CLS row]) = 1.000000` — identical direction.
So instead of extracting the `[CLS]` row ourselves, we read `sentence_embedding` directly.

## 8. L2 normalization (also already done)

Search ranks by **cosine similarity** (angle between vectors). For unit-length vectors, cosine equals
a plain dot product — simpler and faster. So embeddings should have length 1 (L2-normalized).

We VERIFIED that `sentence_embedding` is ALREADY L2-normalized: its measured length is exactly
`1.000000`. So we do NOT normalize ourselves — the model output is ready to store and compare.

(Concepts, if unfamiliar: [pooling](concepts/pooling.md),
[L2 normalization & cosine](concepts/l2-normalization-cosine.md).)

---

## 9. Indexing vs search: the query prefix

bge is an "instruction" model. Per the official model card:
- **Indexed passages**: NO prefix. (`GenerateForIndexingAsync`)
- **Search query**: prepend `Represent this sentence for searching relevant passages: `
  (`GenerateForSearchAsync`).
The prefix is applied internally and never stored. Getting it wrong degrades quality silently, so it
is pinned verbatim from the card.

---

## 10. Object lifetime and thread safety

- Building the tokenizer (reads vocab -> hash map) and the ONNX `InferenceSession` (loads weights into
  memory) are EXPENSIVE. We do this ONCE, at startup, and reuse the objects for every call. In DI they
  are registered as a **singleton**.
- **Thread safety**: ONNX Runtime documents that calling `Run()` on the same `InferenceSession` from
  multiple threads concurrently is safe — no external lock needed. So a single shared session can
  serve concurrent requests (e.g., several searches at once).
- Both the session and tokenizer hold **native** (unmanaged) resources, so the class implements
  `IDisposable` to release them at shutdown.

### Warmup
At startup we run the model once on a dummy input. This (a) pays the one-time JIT/allocation cost then
instead of on the first real request, and (b) lets us VALIDATE that the produced vector length equals
the configured `Dimensions` (384) — failing fast if config and model disagree.
