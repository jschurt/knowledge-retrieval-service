# Chunking

## What it is
**Chunking** is splitting a document's text into small pieces ("chunks") before embedding them. Each
chunk becomes one [embedding](embeddings.md) and one unit of retrieval.

## Why we chunk (and don't embed whole documents)
Two reasons:
1. **Model input limit.** An embedding model reads only up to N tokens at once (512 for our model). A
   20-page manual doesn't fit. → see [tokenization](tokenization.md).
2. **Retrieval precision.** One embedding per whole document would be a blurry average of everything
   it covers. A user asking about "compressor wiring" should get the exact paragraph about it, not a
   vague whole-manual vector. Smaller chunks = sharper, more targeted matches.

So each chunk should be "one coherent idea's worth" of text — big enough to carry meaning, small
enough to be specific.

## The size trade-off
- **Too small** (a sentence): loses context; the embedding is noisy and the match may lack surrounding
  meaning.
- **Too large** (a page): the embedding blurs multiple topics; retrieval is less precise; may exceed
  the token limit.
- We target a middle ground (roughly a few hundred tokens per chunk).

## Overlap
Consecutive chunks share a bit of text at their boundary (**overlap**). Why: an important sentence
might sit right at a cut. Without overlap, the chunk after the cut starts mid-thought and loses
context. Overlap repeats the tail of the previous chunk at the start of the next, so a boundary idea
appears in both — whichever chunk is retrieved still carries the context. The cost is a little
redundancy, which is cheap insurance.

## Example (conceptual)
```
long page text (1000 tokens), chunk size 384, overlap 50:

Chunk 1: tokens   0 .. 384
Chunk 2: tokens 334 .. 718   (repeats 334..384 from chunk 1)
Chunk 3: tokens 668 .. 1000  (repeats 668..718 from chunk 2)
```

## In our project
- We chunk **per page** so every chunk keeps an exact page number (traceability: search can say "page
  3"). The trade-off: a paragraph spanning a page break is split — accepted, documented as a deferred
  "cross-page" improvement. → see [decisions](../decisions.md).
- We use Semantic Kernel's `TextChunker`, which already merges a too-short trailing piece internally.
- `TextChunk` (page + content) is the chunker's output; later it becomes a `ProcessedChunk`
  (chunk + embedding) and finally a `DocumentChunk` (persisted entity).

## Gotchas
- Chunk size must stay under the embedding model's token limit (512), or the tail is truncated.
- Token counts are estimated (~4 chars/token) unless you run the real tokenizer, so target sizes are
  approximate, not exact.
