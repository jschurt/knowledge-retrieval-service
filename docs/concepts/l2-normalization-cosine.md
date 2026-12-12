# L2 normalization & cosine similarity

## Cosine similarity: comparing meaning by direction
An embedding is a point (vector) in a high-dimensional space (384 dims here). Two texts are "similar"
if their vectors point in a **similar direction**. **Cosine similarity** measures exactly that: the
cosine of the angle between two vectors.
- ~1.0 = same direction (very similar meaning)
- ~0.0 = perpendicular (unrelated)
It ignores vector **length** (magnitude) and looks only at **direction**.

## L2 normalization: scale to length 1
**L2 normalization** rescales a vector so its length (its L2 norm) becomes exactly 1, by dividing each
component by the vector's length:
```
length = sqrt(v[0]^2 + v[1]^2 + ... + v[n]^2)
unit[i] = v[i] / length
```
After this, every embedding sits on the unit sphere (length 1), differing only in direction.

## WHY normalization is necessary (not decoration)
Cosine measures DIRECTION and ignores LENGTH. But if you compared vectors with a raw dot product
(without normalizing), LENGTH would distort the result. Example — two vectors with the SAME direction
(same meaning), one twice as long:
```
A = [3, 4]   (length 5)
B = [6, 8]   (length 10, but same direction as A)

raw dot products:
  A . A = 3*3 + 4*4 = 25
  A . B = 3*6 + 4*8 = 50   <- says "A is MORE similar to B than to itself"?! Absurd.
```
The length of B inflated the score, masking what matters (direction). Normalization fixes this by
scaling both to length 1:
```
A_norm = [0.6, 0.8]   (length 1)
B_norm = [0.6, 0.8]   (length 1) -> now IDENTICAL to A, which is correct (same direction)
A_norm . B_norm = 0.6*0.6 + 0.8*0.8 = 1.0   -> cosine 1 => identical meaning
```
Why it matters for us: two texts with the same meaning can produce vectors of different LENGTH (for
internal model reasons). Without normalization, a chunk could look more/less relevant just because its
vector is "bigger", not because it's more relevant. Normalizing removes that distortion — only
direction (meaning) remains.

## Why do both together (the bonus)
For **unit-length** vectors, cosine similarity equals a plain **dot product** (multiply componentwise,
sum). So normalizing every embedding at indexing AND search time both (a) removes the length
distortion above, and (b) makes similarity a cheap, fast dot product instead of a full cosine
computation on every comparison.

## Example
```csharp
// Normalize
float length = MathF.Sqrt(v.Sum(x => x * x));
for (int i = 0; i < v.Length; i++) v[i] /= length;   // now |v| == 1

// Cosine of two normalized vectors == dot product
float cosine = 0;
for (int i = 0; i < a.Length; i++) cosine += a[i] * b[i];
```
In .NET, `System.Numerics.Tensors.TensorPrimitives.CosineSimilarity` / `Dot` do this efficiently
(SIMD-accelerated).

## In our project
The embedding generator L2-normalizes every vector it produces (bge is trained/used with normalized
embeddings). Search then ranks chunks by cosine similarity between the query vector and each chunk
vector, returning the top K. Because vectors are normalized, this is effectively a dot product.

## Gotchas
- Normalize BOTH sides (stored chunk vectors AND the query vector), or the comparison is inconsistent.
- With bge, unrelated texts score around ~0.7, not 0 — so absolute scores are less meaningful than the
  RANKING. We sort by score and take top K rather than trusting an absolute threshold.
- A zero-length vector can't be normalized (division by zero) — a non-issue for real text, but a
  theoretical edge to be aware of.
