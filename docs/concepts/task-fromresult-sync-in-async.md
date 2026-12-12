# Task.FromResult — a synchronous body behind an async-shaped method

## The situation
An interface method returns a `Task` (or `Task<T>`), signaling "this MIGHT be asynchronous". But a
specific implementation may have nothing async to do — its work is CPU-bound and runs in-process. How
do you satisfy the `Task`-returning contract without pretending to be async?

## What Task.FromResult does
`Task.FromResult(value)` wraps a value in an ALREADY-COMPLETED `Task<T>`. The caller can `await` it,
but it completes instantly — no thread is parked, no real asynchrony happens.

```csharp
public Task<float[]> GenerateForSearchAsync(string query, CancellationToken ct = default)
{
    string prefixed = _options.QueryPrefix + query;
    float[] embedding = Embed(prefixed);          // synchronous CPU work (ONNX runs in-process)
    return Task.FromResult(embedding);            // wrap the result in a finished Task
}
```

## Why not just mark it `async`?
Marking a method `async` without any real `await` is misleading and the compiler even warns about it.
`async` sets up a state machine for awaiting something — but here there's nothing to await. Returning
`Task.FromResult(...)` is HONEST: "I implement an async-shaped contract, but my work is synchronous."

## Why the interface is async at all, if our impl is sync
Because the interface must fit ALL implementations, not just ours. A different `IEmbeddingGenerator`
could call a remote embedding API (genuinely async, real network I/O). The interface returns `Task`
so that implementation can be truly async; our local ONNX implementation just completes synchronously
behind the same shape. The contract stays uniform; each implementation is as async as it needs to be.

## In our project
`OnnxEmbeddingGenerator` runs the ONNX model in-process on the CPU — synchronous. So both
`GenerateForSearchAsync` and `GenerateForIndexingAsync` do their work synchronously and return it via
`Task.FromResult(...)`. If we later add a remote-API embedding generator, THAT one would be genuinely
`async`/`await`.

## Gotchas
- Don't wrap synchronous work in `Task.Run(...)` just to "make it async" — that burns a thread pool
  thread for no benefit. For sync work behind an async signature, `Task.FromResult` is correct.
- If the sync work is heavy and called from a request thread, it still blocks that thread while it
  runs (there's no magic). Async shape != non-blocking. (For us, indexing runs in the background and
  a single search embed is fast, so this is fine.)
- For a non-generic `Task` (no return value), the equivalent is `Task.CompletedTask`.
