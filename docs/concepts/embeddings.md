# Embeddings (the concept)

## What it is
An **embedding** is a piece of text turned into a fixed-length list of numbers (a **vector**) that
captures its **meaning**. Texts with similar meaning get vectors that are close together; unrelated
texts get vectors far apart. The vector is a point in a high-dimensional space (384 dimensions for our
model), and "meaning similarity" becomes "geometric closeness".

## Why it matters
It lets a computer compare texts by MEANING, not by exact words. "How do I set up the compressor?" and
"compressor installation steps" share almost no keywords but mean nearly the same thing — their
embeddings land close together. This is what makes semantic search (the "R" in RAG) possible. →
see [RAG overview](rag-overview.md).

## The intuition: meaning as a location
Imagine a map where every phrase is a pin. Phrases about "cooling" cluster in one area, phrases about
"electrical wiring" in another. An embedding is the pin's coordinates. Instead of a 2D map, the model
uses **384 coordinates** (dimensions), giving it enough room to separate subtle differences in meaning.

You don't design these dimensions; the model learned them from massive amounts of text during
training. Each dimension is some abstract feature of meaning — not human-readable, but collectively
they position related texts near each other.

## How similarity is measured
Closeness is measured by the **angle** between two vectors, via **cosine similarity** (~1 = same
direction/meaning, ~0 = unrelated). We keep vectors at length 1 (L2-normalized) so this comparison is
a fast dot product. → see [L2 normalization & cosine](l2-normalization-cosine.md).

## Example (conceptual)
```
"install the compressor"      -> [ 0.021, -0.043, 0.11, ... ]  (384 numbers)
"compressor setup guide"      -> [ 0.019, -0.041, 0.10, ... ]  (very close -> high cosine)
"warranty return policy"      -> [-0.087,  0.150, 0.02, ... ]  (far away -> low cosine)
```
The first two point in nearly the same direction; the third points elsewhere.

## In our project
Each document chunk is embedded into a 384-dim vector and stored in `DocumentChunk.Embedding`. At
search time the query is embedded the same way and compared to all chunk vectors; the closest chunks
are returned. The vectors are produced by a local ONNX model — full mechanics in
[embeddings explained](../embeddings-explained.md).

## Gotchas
- **Same dimension everywhere.** Every embedding must be the same length (384) to be comparable. The
  model always outputs 384 numbers regardless of input length. → see [pooling](pooling.md).
- **Absolute scores can mislead.** With our model, even unrelated texts score ~0.7, not 0. What
  matters is the RANKING (which chunks score highest), not a fixed threshold.
- **Semantic, not literal.** Great for meaning, weak for exact codes/part numbers — a known
  limitation addressed later by hybrid search.
- **Model-specific.** An embedding only makes sense compared to other embeddings from the SAME model.
  Change the model → you must re-embed everything.
