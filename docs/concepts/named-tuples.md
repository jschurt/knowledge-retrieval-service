# Named tuples (C#) — and when to use them

## What it is
A tuple lets a method return SEVERAL values at once without defining a type. A NAMED tuple gives each
value a label, so callers read `.InputIds` instead of `.Item1`.

```csharp
private (long[] InputIds, long[] AttentionMask, long[] TokenTypeIds) Tokenize(string text) { ... }

var t = Tokenize("hello");
long[] ids = t.InputIds;          // readable, thanks to names
// deconstruct into separate variables:
var (ids2, mask, types) = Tokenize("hello");
```

## When a tuple is the RIGHT choice
Use a named tuple when the grouping is:
- **Internal / private** — not part of a public API surface.
- **Local / short-lived** — returned and immediately consumed, not stored or passed around widely.
- **Ad hoc** — a one-off "these few values travel together here", with no behavior and no identity.

It's the lightweight option: zero extra types, no file, no ceremony.

## When to prefer a record (or class) INSTEAD
Switch to a [record](record-types.md) (or class) when the group is:
- **Public / part of an API or interface** — callers deserve a real named type they can reference.
- **Reused in several places** — a named type avoids repeating the same tuple shape everywhere.
- **Meaningful as a concept** — it represents a domain thing (e.g., `TextChunk`, `ProcessingResult`),
  not just "some values that happen to travel together".
- **Needs value equality, a good ToString, or to be a dictionary key** — records give those; tuples'
  ergonomics are weaker for that.

Rule of thumb: **tuple for a private, local, one-off group; record for a named, reused, meaningful
concept.**

## In our project
- **Tuple:** `OnnxEmbeddingGenerator.Tokenize` returns `(long[] InputIds, long[] AttentionMask,
  long[] TokenTypeIds)` — a private helper's output, consumed immediately by the same class. No need
  for a dedicated type.
- **Record:** the ingestion pipeline stages (`TextChunk`, `ProcessedChunk`, `ProcessingResult`, ...)
  are records — they are meaningful, reused concepts that cross method/class boundaries.

## Gotchas
- Tuple element names are a compile-time convenience; they aren't preserved the way a real type's
  members are (e.g., across some reflection/serialization boundaries). Another reason to prefer a
  record for anything public or serialized.
- Don't let a tuple grow into a "mini object" with many fields and implicit meaning — that's a signal
  it should become a record.
