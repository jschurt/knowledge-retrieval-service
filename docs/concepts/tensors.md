# Tensors (and shape)

## What it is
A **tensor** is just a block of numbers with a defined **shape** (how many dimensions, and the size of
each). "Tensor" is the umbrella term for arrays of ANY number of dimensions.

**The key trick: each dimension is "a list of the level below."** A matrix is a list of vectors; a 3-D
tensor is a list of matrices; a 4-D tensor is a list of cubes. Same rule every time.

### Climbing the dimensions
```
0-D  Scalar:  5                        one number.            shape []          (0 indices)
1-D  Vector:  [10, 20, 30]             a list of numbers.     shape [3]         (1 index:  [0]=10)
2-D  Matrix:  [[10, 20, 30],           a list of vectors      shape [2, 3]      (2 indices: [1,2]=60)
               [40, 50, 60]]           (a table).
3-D          [[[10,20,30],             a list of matrices     shape [2, 2, 3]   (3 indices: [1,0,2]=90)
               [40,50,60]],            (a stack/cube of
              [[70,80,90],              tables).
               [11,12,13]]]
4-D          a list of 3-D cubes.      e.g. a batch of images: shape [32, 224, 224, 3]
                                       "32 images, each 224x224 with 3 color channels" (4 indices)
```

**Golden rule:** the number of dimensions = the number of indices needed to reach a single number.
And each new dimension is just "a list of the previous one". There's no limit (5-D, 6-D...), but in
practice you rarely go past 4-D.

A vector IS a 1-D tensor; a matrix IS a 2-D tensor. Same concept, different depth.

### The dimensions in OUR project
- Model INPUTS are 2-D: `[1, tokens]` = 1 text x N tokens (a 1-row table).
- Output `last_hidden_state` is 3-D: `[1, tokens, 384]` = 1 text x N tokens x 384 numbers per token
  (a cube: a stack of token-by-384 tables).
- Output `sentence_embedding` is 2-D: `[1, 384]` = 1 text x 384 numbers (a 1-row table: the final
  vector).

## Shape is what matters
A tensor is defined by its **shape** — the sizes of its dimensions, written in brackets:
- `[5]`      -> 1-D, five numbers.
- `[1, 5]`   -> 2-D, one row of five columns.
- `[3, 5]`   -> 2-D, three rows of five columns.

ML models require inputs in a specific shape; feeding the wrong shape is an error.

## Why our model wants `[1, len]`, not `[len]`
When we inspected the model, its inputs had shape `[-1, -1]` — two dynamic dimensions:
- dimension 1 = **batch** (how many texts at once),
- dimension 2 = **length** (how many tokens).

We send ONE text of, say, 5 tokens, so the shape is `[1, 5]` = "1 text, 5 tokens". Even for a single
text, the model requires BOTH dimensions (batch = 1). It wants a 1-row table, not a bare list:
```
ids:  [101, 16500, 1996, 29329, 102]        conceptually [5]

as a [1, 5] tensor (what the model wants):
  row 0 (text 1):  [101, 16500, 1996, 29329, 102]     1 row, 5 columns
```
If we ever batched 3 texts (Option B), the shape would be `[3, N]` — 3 rows. Since we do one at a
time, it's always `[1, N]`. See [batching and padding](batching-and-padding.md).

## In our project (DenseTensor)
ONNX Runtime represents a tensor with `DenseTensor<T>`:
```csharp
var tInput = new DenseTensor<long>(inputIds, new[] { 1, len });
//                          ^type    ^the numbers   ^the shape [1, len] = 1 text, len tokens
```
"Dense" means every value is present (the opposite, "sparse", stores mostly-empty data — not us). We
build three such tensors (input_ids, attention_mask, token_type_ids), all shape `[1, len]` and type
`long` (the model's inputs are Int64), and pass them to the model.

## Gotchas
- Shape mismatch is a common runtime error. The model's dynamic `-1` dims accept any size, but the
  NUMBER of dimensions (here 2) is fixed — you must provide `[batch, length]`, not `[length]`.
- Tensor element type must match what the model declares (Int64 here) — see [the model's
  inputs](model-inputs.md).
