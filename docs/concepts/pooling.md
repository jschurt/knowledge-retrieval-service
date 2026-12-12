# Pooling

## First: why does the model output ONE vector PER token?
A transformer does not output a single "sentence vector". It outputs one vector per token — a grid of
T tokens x D numbers (D = 384 here). To understand pooling, you must first understand why.

There are two moments where "word becomes a vector":
- **Input (before the model):** each token becomes a FIXED vector from a lookup table — the word's
  meaning in ISOLATION. "bank" always maps to the same input vector, regardless of sentence.
- **Output (after the model):** each token becomes a NEW vector — the word UNDERSTOOD IN CONTEXT of
  this specific sentence. Now "bank" in "sat on the bank" and "bank" in "went to the bank" come out
  DIFFERENT, because the surrounding words differ.

The model turns isolated-word vectors into context-aware vectors. It does this via **attention**:
each word "looks at" all the other words and adjusts its own meaning based on them. Example: in
"the cat didn't climb because it was tired", to represent "it", the model looks at the other words
and resolves that "it" = "the cat". The output vector for each token is that token refined by the
whole sentence.

So there are N output vectors because there are N tokens, each one contextualized. Same token can
yield different output vectors in different sentences.

(Simplified: real transformers stack many layers repeating this "looking", and the math is dense.
The intuition — "each output vector = the word refined by context via attention" — is what matters.)

## What it is
We get one vector per token (the T x D grid above), but we want ONE vector for the WHOLE text (to
store and compare). **Pooling** is the step that reduces the per-token vectors into a single
sentence/passage vector.

## The common strategies
- **CLS pooling**: take only the vector of the first token, `[CLS]`. BERT is trained so this special
  token aggregates the sequence's meaning.
- **Mean pooling**: average all real token vectors (using the attention mask to skip padding).
- **Max pooling**: element-wise maximum across token vectors.

All produce a same-size vector; they differ in which information survives the reduction.

## Example (CLS pooling)
```
last_hidden_state (T x 384):
  row 0  -> [CLS] token vector   <-- CLS pooling takes THIS row
  row 1  -> "install" vector
  row 2  -> "the" vector
  ...
sentenceVector = last_hidden_state[0];   // the [CLS] row, 384 numbers
```

## In our project
`bge-small-en-v1.5` uses **CLS pooling** — confirmed from the model's own `1_Pooling/config.json`
(`"pooling_mode_cls_token": true`, `"pooling_mode_mean_tokens": false`). So our code takes the first
row of `last_hidden_state` as the embedding. This is pinned to the source of truth because using the
wrong pooling (e.g., mean) would silently degrade search quality with no error.

## Gotchas
- Pooling choice is model-specific. Don't assume mean (common elsewhere, e.g. all-MiniLM) — check the
  model's pooling config.
- After pooling we still [L2-normalize](l2-normalization-cosine.md) the vector.
