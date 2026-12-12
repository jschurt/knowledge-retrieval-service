# Embedding models vs LLMs

These are both "AI models" trained on text, but they do fundamentally different jobs. Confusing them
is common, so this file pins the distinction.

## Embedding model (text -> vector)
- **Input:** a piece of text. **Output:** a fixed-length vector of numbers (an [embedding](embeddings.md)).
- **Job:** represent MEANING as a location in space, so texts can be COMPARED for similarity.
- **Does NOT generate text.** It never writes sentences; it only measures/represents.
- Small and fast (ours is ~32 MB, runs on CPU). Used for search, clustering, deduplication.
- Example: `bge-small-en-v1.5` — the model THIS service uses.

## LLM (text -> generated text)
- **Input:** a prompt (text). **Output:** newly written text (an answer, a summary, code).
- **Job:** GENERATE fluent language, reason, follow instructions.
- Large and expensive (billions of parameters; usually GPU/cloud). Example: Claude, GPT.
- Used for the "G" in RAG — writing the final answer from retrieved context.

## Side by side
```
Embedding model:   "install the compressor"  ->  [0.021, -0.043, ...]   (numbers, for comparison)
LLM:               "how do I install it?"     ->  "To install the compressor, first cut power, then..."  (a written answer)
```

## Why this matters for us
- Our service uses ONLY an embedding model (the "R"): text in, vector out, compare, return chunks.
- We deliberately have NO LLM (no generation). The future full solution adds an LLM (via Bedrock) as a
  separate consumer that calls our search and generates answers. → see
  [RAG overview](rag-overview.md) and [architecture overview](../architecture-overview.md).
- This is why a "search query" reaching us is NOT a chat conversation — it's a short text to embed and
  match. The LLM consumer distills the user's long question into a focused query before calling us.

## Gotchas
- Don't send a giant conversational prompt to an embedding model expecting a smart answer — it returns
  a vector, and a long, multi-topic input produces a "blurry" average vector (worse retrieval).
- Embeddings from different models are not comparable. The embedding model and the LLM are independent
  choices; swapping one doesn't require swapping the other.
