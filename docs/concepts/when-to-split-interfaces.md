# When to split into multiple interfaces (vs one)

A recurring judgment call: should two responsibilities be TWO interfaces or ONE? Too few interfaces
couples unrelated things; too many is cerimony ("interface-itis"). Here's the criterion.

## The criterion
Split into separate interfaces when the responsibilities **vary independently**. Concretely, separate
when ANY of these hold:
- There are (or will be) **many implementations** of one but not the other.
- One can be **swapped or extended without touching** the other.
- They represent **genuinely different roles** (one does X, the other decides/coordinates).

Keep them together (one interface) when they are always used as a unit, always 1-to-1, and change for
the same reasons. Merging avoids empty ceremony; splitting avoids coupling. Neither extreme is free —
every interface has a cost (a file, an indirection, one more thing to navigate).

## Worked examples from this project

### Clearly SEPARATE: ITextExtractor vs ITextExtractorSelector
- `ITextExtractor`: MANY implementations (PlainText, Html, Pdf, future Word...). One per format.
- `ITextExtractorSelector`: ONE implementation, whose job is to CHOOSE among the extractors.
- Different roles: an extractor "knows how to read one format"; the selector "knows which extractor to
  use". The selection logic belongs to NO individual extractor — it's about the set.
- They vary independently: add an extractor without touching the selector; change selection logic
  without touching extractors. This is textbook "separate". Merging would create a knot (would a PDF
  extractor know about the HTML one?).

### Separate (embed vs compare): IEmbeddingGenerator vs IVectorSimilarity
Producing a vector from text and comparing two vectors are different concerns with different
dependencies (a model+tokenizer+inference vs pure math). The decisive test: they change for DIFFERENT
reasons. `IEmbeddingGenerator` has many plausible implementations (ONNX local, Bedrock remote, ...);
`IVectorSimilarity` is cosine — the same math for ANY embedding, one implementation forever.

Concretely: if they were ONE interface (`Generate` + `CalculateSimilarity`), a future `Embeddings.Bedrock`
backend would have to RE-implement the cosine math it doesn't own. Separated, Bedrock implements only
`IEmbeddingGenerator`, and the single `VectorSimilarity` (cosine) is reused unchanged across every
backend. The similarity is ORTHOGONAL to the generator — that orthogonality is why they're separate.

(Weaker than extractor/selector, stronger than cleaner/chunker. Note: `VectorSimilarity` currently
lives in the Onnx.Bert project for convenience, though it contains no ONNX/BERT code — pure cosine.
Moving it to a more generic project would be over-engineering now, but it's a small known impurity.)

### Debatable (sequential 1-to-1): ITextCleaner vs ITextChunker
- Both have ONE implementation, are sequential pipeline steps (clean -> chunk), always used together.
- The case for splitting is WEAKER here. A single `ITextProcessor` with Clean + Chunk would be
  defensible.
- We kept them separate for modest gains: single-responsibility (cleaning = regex/normalize; chunking
  = token counting/overlap — they change for different reasons), isolated testability, and possible
  independent reuse (clean without chunking). These are real but small benefits; merging would not
  have been wrong. This is a granularity preference, not an absolute.

## The smell in BOTH directions
- Too FEW interfaces: unrelated responsibilities coupled; hard to swap/test one without the other.
- Too MANY interfaces: ceremony; an interface for every class even when there's only ever one
  implementation and no independent variation. "Will this ever have a second implementation or vary
  on its own?" — if clearly never, a plain class may be enough.

Rule of thumb: separate when responsibilities vary independently or there are many implementations of
one; otherwise a single interface (or even no interface) is fine.
