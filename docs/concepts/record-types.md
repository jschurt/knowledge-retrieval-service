# record types (C#)

## What it is
A `record` is a class (or struct) that the C# compiler enriches for holding **data**. You declare the
data once and the compiler generates value-based equality, a readable `ToString()`, a copy-with-changes
helper (`with`), and (for positional records) a constructor and deconstruction.

## Why it matters
Plain classes compare by **reference** (identity): two objects with identical contents are considered
different. For data-holding types (DTOs, value objects, pipeline stages) you usually want the opposite:
two objects with the same values ARE equal. Records give you that without hand-writing `Equals` and
`GetHashCode`.

## Example
```csharp
// Positional record: one line declares the data + constructor + equality + ToString + Deconstruct.
public record TextChunk(int? PageNumber, string Content);

var a = new TextChunk(1, "hello");
var b = new TextChunk(1, "hello");

bool sameValue = a == b;      // TRUE  -> value equality (a plain class would be false here)

// Non-destructive copy: make a changed copy without mutating the original.
var c = a with { PageNumber = 2 };   // c = (2, "hello"); a is unchanged
```

Compare with a plain class, where `a == b` would be **false** unless you manually override equality.

## In our project
We use records for the ingestion pipeline stages and DTOs: `ExtractedText`, `TextChunk`,
`ProcessedChunk`, `ProcessingResult`, `ExtractionResult`, `SearchResult`, `DomainError`. They are
immutable-ish data carriers where "same values = same thing" is the natural semantics, and `with`
lets us produce a modified stage cheaply (e.g., a cleaned page = `page with { Text = cleaned }`).

## Gotchas
- Value equality also means a **generated `GetHashCode` based on contents** — which is exactly what
  you want if you use a record as a dictionary key (see [Dictionary and hashing](dictionary-and-hashing.md)).
- Records are still reference types by default (`record class`). The `with` copy is a **shallow** copy:
  nested mutable objects are shared, not cloned.
- Don't use a record just because it's shorter; use it when **value semantics** is what you mean.
