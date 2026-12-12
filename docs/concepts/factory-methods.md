# Factory methods (Create vs new)

## What it is
A **factory method** is a static method that builds and returns an instance of a class, used INSTEAD
of a public constructor. You call `SomeType.Create(...)` rather than `new SomeType(...)`. Whether a
class offers `new` or `Create` is a decision made by the class's author — as a caller, you use
whichever the class exposes.

## Why an author uses a factory instead of a constructor
1. **Async construction.** A C# constructor can NEVER be `async`. If building the object needs async
   work (e.g., reading a file from disk), the class hides the constructor and exposes
   `CreateAsync(...)` (and often a sync `Create(...)`), which does the work then constructs.
2. **Meaningful names / multiple ways to build.** Constructors have no name and differ only by
   parameter types. Factories can be named: `CreateFromFile`, `CreateFromStream`, etc.
3. **Return flexibility.** A factory may return a cached instance, or a subtype, or validate inputs
   before constructing — a plain `new` always creates a brand-new instance of exactly that type.

## Example
```csharp
// Factory: the class has no public constructor; it reads a file, so it also offers an async variant.
BertTokenizer tokenizer = BertTokenizer.Create(vocabFilePath);        // sync factory
BertTokenizer tokenizer2 = await BertTokenizer.CreateAsync(vocabFilePath); // async factory (file I/O)

// Plain constructor: this class exposes a public constructor, so you use new.
var session = new InferenceSession(modelPath);
```

## How to know which to use
You don't choose — the class does. If it has a public constructor, use `new`. If it only exposes
`Create`/`CreateAsync` (no public constructor), use that; there's usually a reason (often async I/O).

## In our project
- `BertTokenizer.Create(vocabPath)` — the tokenizer has no public constructor; it reads `vocab.txt`
  (I/O), hence a factory (with an async `CreateAsync` variant available).
- `new InferenceSession(modelPath)` — ONNX Runtime's session exposes a public constructor.

## Gotchas
- If a factory has an async variant (`CreateAsync`), prefer it when you're already in async code and
  the work is I/O-bound (like reading a model/vocab file), to avoid blocking a thread.
- Don't confuse this with the "Factory" design pattern (a separate object that creates others); a
  factory *method* is just a static creator on the type itself.
