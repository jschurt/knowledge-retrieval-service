# Dependency injection & service lifetimes

## What it is
**Dependency injection (DI)** is a pattern where a class receives its collaborators (dependencies)
from the outside instead of creating them itself. In .NET, a **DI container** builds objects and hands
them to constructors automatically. You register "for this interface, use this implementation", and
the container wires everything up.

## Why it matters
- **Decoupling**: a class depends on an interface, not a concrete type — you can swap implementations
  (real vs test double, disk vs cloud) without changing the class.
- **Lifetime management**: the container decides when objects are created and disposed.

## Service lifetimes
When you register a service, you choose how long each instance lives:
- **Transient**: a new instance every time it is requested. For cheap, stateless helpers.
- **Scoped**: one instance per "scope" — in a web app, per HTTP request. Good for things that should
  be shared within a request but not across requests (e.g., EF Core `DbContext`).
- **Singleton**: one instance for the whole application lifetime. For expensive, shareable,
  thread-safe things.

## How to CHOOSE the lifetime (a practical rule)
Defaulting everything to Scoped usually works, but has two costs: it recreates stateless objects per
request for no reason, and it hides cases that MUST be singleton (like an expensive model). Decide with:

1. Does it hold state that belongs to ONE request (e.g., EF `DbContext`'s change tracker)? -> **Scoped**.
2. Is it EXPENSIVE to build and reusable (e.g., an ML model in memory)? -> **Singleton**.
3. Is it stateless, cheap, pure logic? -> **Singleton** (if thread-safe) for efficiency, or **Transient**.
4. Unsure between singleton/scoped for something stateless? Scoped is the safe default; singleton is
   the efficient one.

## How do I know it's "stateless"?
Stateless = the class does not hold data that CHANGES between calls. Check its FIELDS:
- Fields are only injected dependencies (services, options, logger) that never change after the
  constructor, and methods only READ them -> **stateless**. Data flows in via parameters and out via
  return values; nothing accumulates on the instance.
- A field is MODIFIED by methods (a counter, a growing list, a "partial result") -> **stateful**.

The test: look at the fields and ask "does any method WRITE to a field?" No -> stateless.

Examples from our project:
- `VectorSimilarity`: NO fields at all. Data enters as params (`a`, `b`), leaves as return value.
  Textbook stateless.
- `TextExtractorSelector`: one field `_extractors`, but it is injected once and only READ (never
  modified). Still stateless in the sense that matters (no per-call mutable state).
- `AppDbContext`: stateful — it tracks the entities changed in THIS transaction. That state is
  per-request, so it must be Scoped (sharing it across requests would leak one request's changes).

## How do I know it's "thread-safe"? (only matters for Singleton)
A singleton instance is SHARED, and on a web server many requests (threads) use it AT THE SAME TIME.
- **Stateless -> automatically thread-safe.** With no mutable shared state, there's nothing for
  threads to corrupt; each call uses only its own parameters (on its own thread's stack).
- **Stateful -> dangerous as a singleton.** Two threads modifying the same field concurrently is a
  race condition (corrupted data). Either don't make it a singleton, or protect the state with locks.
- **Uses an external/native resource?** Whether concurrent use is safe depends on the LIBRARY, not
  your code — VERIFY in the library's docs. Example: `OnnxEmbeddingGenerator` holds an ONNX
  `InferenceSession` (read-only after construction); we confirmed in ONNX Runtime's docs that `Run()`
  is thread-safe, so a shared singleton is fine.

## Example
```csharp
// Registration (API startup)
builder.Services.AddSingleton<IEmbeddingGenerator, OnnxEmbeddingGenerator>();  // one for the app
builder.Services.AddDbContext<AppDbContext>();                                 // scoped by default
builder.Services.AddScoped<IDocumentRepository, DocumentRepository>();          // one per request

// Consumption: the container injects the dependency via the constructor
public class DocumentSearchService(IEmbeddingGenerator embeddings, IDocumentRepository repo) { ... }
```

## In our project
- **Singleton**: `OnnxEmbeddingGenerator` — loading the ONNX model + tokenizer is expensive, the
  objects are reusable, and ONNX Runtime's `Run()` is thread-safe, so one shared instance serves all
  requests. See [ONNX and ONNX Runtime](onnx-and-runtime.md).
- **Scoped**: `AppDbContext`, `DocumentRepository`, `UnitOfWork` — one per request; the repository and
  unit of work MUST share the same `DbContext` instance so staged changes are seen by `SaveChanges`.
- The container also disposes services that implement [IDisposable](idisposable.md) at the end of
  their lifetime (singletons at app shutdown, scoped at request end).

## Gotchas
- **Captive dependency**: never inject a Scoped (or Transient) service into a Singleton — the
  singleton would capture one request's instance forever. (A singleton needing a scoped service must
  create a scope explicitly.)
- A singleton must be **thread-safe**, since many requests use the same instance concurrently.
- Registering the wrong lifetime for `DbContext` (e.g., singleton) causes subtle, serious bugs.
