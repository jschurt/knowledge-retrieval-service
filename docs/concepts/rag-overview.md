# RAG overview (Retrieval-Augmented Generation)

This is the conceptual entry point. It tells the whole story end to end and links to the dedicated
files for each building block.

## The problem RAG solves
A large language model (LLM) is great at writing fluent answers, but it only "knows" what it saw
during training. It does not know YOUR private documents (HVAC manuals, SOPs), and when asked about
things it doesn't know, it may **hallucinate** (make up plausible-sounding but wrong answers).

**RAG (Retrieval-Augmented Generation)** fixes this by giving the LLM the relevant facts at question
time. Instead of "answer from memory", it becomes "here are relevant excerpts from the real documents;
answer using these". The answer is grounded in real sources and can cite them.

## The two halves: R and G
- **Retrieval (R):** given a question, find the most relevant pieces of the document collection.
- **Generation (G):** feed those pieces + the question to an LLM, which writes the final answer.

**This service is the R.** It does not do generation — there is no LLM here. A separate consumer (an
LLM with tools) does the G. See [architecture overview](../architecture-overview.md#how-it-will-be-used).

## How retrieval actually works (the pipeline)
You cannot just keyword-match — users phrase things differently than the documents. RAG uses
**semantic** search: match by *meaning*, not exact words. The steps:

1. **Ingest & chunk.** Documents are split into small pieces called **chunks**, because you can't
   embed a whole document meaningfully and you want precise hits. → see [chunking](chunking.md).
2. **Embed.** Each chunk is turned into an **embedding**: a vector (list of numbers) that captures its
   meaning, produced by an **embedding model**. → see [embeddings](embeddings.md) and
   [embedding models vs LLMs](embedding-models-vs-llms.md).
3. **Store** the chunk + its vector.
4. **Query.** At search time, the user's query is embedded the same way, and we find the chunks whose
   vectors are closest in meaning — by **cosine similarity**. → see
   [L2 normalization & cosine](l2-normalization-cosine.md).
5. **Return** the top matching chunks (with their source: file, page) to the consumer, which (in the
   full RAG) hands them to an LLM to generate the answer.

## The mechanics under the hood (deeper links)
Turning text into an embedding is itself a small pipeline:
- [tokenization](tokenization.md) — text becomes token ids the model understands.
- [ONNX & runtime](onnx-and-runtime.md) — how we run the model locally, offline, in .NET.
- [pooling](pooling.md) — reducing per-token outputs to one vector per chunk.
- [L2 normalization & cosine](l2-normalization-cosine.md) — making vectors comparable by direction.
The full assembled pipeline is in [embeddings explained](../embeddings-explained.md).

## Why this split is powerful
- The R service is reusable: any consumer (a chat, a support tool, an agent) can call it.
- Generation concerns (prompting, hallucination, token cost, model choice for answers) stay OUT of
  this service. We own retrieval quality; consumers own answer quality.

## Our known retrieval limitations (honest)
- Pure semantic search is weak at **exact identifiers** (part/model numbers like "XR-4471-B").
  Future fix: hybrid search (semantic + keyword). → see [decisions](../decisions.md).
- Diagrams/scanned images aren't understood (text-only). English-only model for now.
