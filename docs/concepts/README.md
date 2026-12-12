# Concepts glossary

Reusable building blocks, each explained from scratch with examples. System docs link here instead
of re-explaining. If you hit an unfamiliar term while reading a system doc, its concept file is here.

Each concept file follows the same shape:
1. **What it is** — plain-language definition.
2. **Why it matters / the problem it solves.**
3. **Example** — concrete, runnable-ish snippet.
4. **In our project** — where and why we use it here.
5. **Gotchas** — honest caveats and common mistakes.

## Index

### RAG fundamentals (start here)
- [RAG overview](rag-overview.md) — the whole idea end to end; links to everything else.
- [Embeddings](embeddings.md) — meaning as a vector/point in space.
- [Embedding models vs LLMs](embedding-models-vs-llms.md) — text->vector vs text->generated text.
- [Chunking](chunking.md) — why and how we split documents into pieces.

### C# / .NET language & platform
- [record types](record-types.md) — value-based classes for immutable data.
- [Dictionary and hashing](dictionary-and-hashing.md) — how hash maps give O(1) lookup.
- [hashing: cryptographic vs non-cryptographic](hashing-cryptographic-vs-not.md) — SHA-256 vs GetHashCode.
- [IDisposable and native resources](idisposable.md) — deterministic cleanup of unmanaged resources.
- [When to split into multiple interfaces](when-to-split-interfaces.md) — one interface or two? the criterion.
- [Dependency injection & service lifetimes](dependency-injection-lifetimes.md) — singleton/scoped/transient.
- [Task.FromResult (sync body, async shape)](task-fromresult-sync-in-async.md) — returning a done Task.
- [Factory methods (Create vs new)](factory-methods.md) — why some classes use `.Create(...)` not `new`.
- [Options reload (IOptions/Snapshot/Monitor)](options-reload.md) — does editing appsettings need a restart?
- [Open generic registration](open-generic-registration.md) — registering `Foo<>` for any T; why typeof.
- [Named tuples](named-tuples.md) — lightweight multi-value returns, and when to prefer a record.
- [Discards (`_`)](discards.md) — intentionally ignoring a value a method forces on you.
- [Dates & time zones (DateTime vs DateTimeOffset)](dates-and-timezones.md) — why timestamps use DateTimeOffset in UTC.

### Machine learning / embeddings
- [ONNX and ONNX Runtime](onnx-and-runtime.md) — running a neural net without Python.
- [Tokenization (WordPiece)](tokenization.md) — turning text into token ids.
- [Tensors (and shape)](tensors.md) — blocks of numbers with a shape; why the model wants [1, len].
- [The model's inputs](model-inputs.md) — input_ids, attention_mask, token_type_ids (with examples).
- [Batching and padding](batching-and-padding.md) — why batch needs padding; why we run one-at-a-time.
- [Pooling](pooling.md) — reducing per-token vectors to one sentence vector.
- [Query prefix](query-prefix.md) — the instruction text bge prepends to search queries.
- [L2 normalization & cosine similarity](l2-normalization-cosine.md) — comparing vectors by direction.

> This index grows as we build. When a new base concept appears in the code, it gets a file here.
