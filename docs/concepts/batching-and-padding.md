# Batching and padding (and why we chose one-at-a-time)

## Where "several texts" come from
When we INDEX a document, the `DocumentProcessor` splits it into chunks — a 20-page manual might
become ~80 chunks. Each chunk must become one embedding. So indexing one document means embedding
MANY texts (the chunks). That is why `GenerateForIndexingAsync` takes a LIST of texts, not one.
(Search is the opposite: always ONE query text.)

There are two ways to run the model over those many texts.

## Option B: batch (run all at once) — and why it needs padding
Running all texts in a SINGLE model call is faster (one call instead of N). But there is a physical
constraint: the model runs on a **tensor** — a rectangular grid of numbers. Rectangular means every
row must have the SAME length. Texts have different lengths, so we must make them equal first.

We do that with **padding**: append the `[PAD]` token (id 0) to the shorter texts until they all match
the longest one's length.

But `[PAD]` is fake filler — not real content. If the model treated it as content, it would pollute
the result. So the **attention_mask** marks each real token with `1` and each `[PAD]` with `0`, telling
the model "ignore the 0 positions".

### Example — batching two chunks
```
Chunk A: "install compressor"      (shorter -> needs padding)
Chunk B: "check the wiring now"    (longer -> sets the row length)

After tokenizing (with [CLS]/[SEP]) and padding A up to B's length:

              pos:   0     1        2       3      4     5
Chunk A ids:      [ 101,  7529,   9800,   102,    0,    0  ]   <- two [PAD] (id 0) added at the end
Chunk A mask:     [  1,    1,      1,      1,     0,    0  ]   <- 0s: "ignore, it's padding"

Chunk B ids:      [ 101,  4638,   1996,  9689,  2085,  102 ]   <- no padding needed
Chunk B mask:     [  1,    1,      1,     1,     1,     1  ]   <- all real

token_type_ids:   all 0 for both (single sentence each)
```
Now both rows have length 6, so they stack into a rectangular 2 x 6 grid the model can process in one
call. The mask's 0s ensure the `[PAD]` positions don't affect chunk A's embedding.

## Option A: one text at a time — no padding needed
If we run the model separately for each text, each call has exactly ONE text. There is nothing to
line up, so there is NO padding, and the attention_mask is simply all `1`s every time:
```
Chunk A alone:  ids  [ 101, 7529, 9800, 102 ]
                mask [  1,   1,    1,    1  ]      <- all real, no [PAD], no 0s
```
Simpler: no padding logic, no ragged lengths, the mask is trivial. The cost is N model calls instead
of one.

## Our decision: Option A (one at a time)
We chose **A** for now. Reasons:
- **Simplicity** to build, read, and debug — critical while learning. No padding machinery, mask is
  always all 1s.
- **Indexing runs in the background** (when a document is uploaded), not in a latency-critical loop,
  so N calls vs 1 call does not hurt the user experience.
- Batch efficiency (B) is an OPTIMIZATION we can add later IF we measure that indexing is too slow at
  real volume — same "don't pay upfront" principle we used for the quantized model.

The interface does not change: `GenerateForIndexingAsync` still takes the list; internally it just
loops, embedding one text per model call.

## Gotchas
- Even in Option A, the model still expects all three inputs (input_ids, attention_mask,
  token_type_ids) — the mask is just all 1s. See [the model's inputs](model-inputs.md).
- If we ever switch to B, the padding length should be capped at MaxTokens (512), and each text still
  truncated to that cap before padding.
