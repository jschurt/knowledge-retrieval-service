# IDisposable and native resources

## What it is
`IDisposable` is a .NET interface with a single method, `Dispose()`, that a type implements to
**release resources deterministically** — right when you're done, not "whenever". You typically use
it via `using`, which calls `Dispose()` automatically at the end of the scope.

## Why it matters
The .NET garbage collector (GC) automatically frees **managed** memory, but only eventually, and it
does NOT know how to release **unmanaged** (native) resources: file handles, network sockets, database
connections, OS memory allocated by a native library. Those must be released explicitly, or you leak
them (e.g., "too many open files", memory that never comes back). `IDisposable` is how a type says
"I hold something the GC can't clean up — call me when you're done."

## Example
```csharp
// `using` guarantees Dispose() runs even if an exception is thrown.
using (var stream = File.OpenRead("manual.pdf"))
{
    // ... use the file handle ...
}   // <- stream.Dispose() called here, releasing the OS file handle

// A class that OWNS a disposable field disposes it in its own Dispose:
public sealed class Thing : IDisposable
{
    private readonly SomeNativeResource _res = new();
    public void Dispose() => _res.Dispose();
}
```

## In our project
The embedding generator holds an ONNX Runtime `InferenceSession` (and a tokenizer) that allocate
**native** memory to hold the model weights. The GC cannot free that native memory, so the generator
implements `IDisposable` and disposes the session at shutdown. Because the generator is a long-lived
**singleton** (see [dependency injection & lifetimes](dependency-injection-lifetimes.md)), the DI
container disposes it when the application stops.

Other disposables we use: file `Stream`s (extractors, file storage), the EF Core `DbContext`.

## Two `using` syntaxes (same effect)
```csharp
// Statement form (block): Dispose runs at the closing brace — the disposal point is explicit.
using (var results = session.Run(inputs))
{
    return results.First(...).AsEnumerable<float>().ToArray();
}   // <- results.Dispose() here (before the method actually returns)

// Declaration form: Dispose runs at the end of the enclosing scope (usually the method) — leaner.
using var results = session.Run(inputs);
return results.First(...).AsEnumerable<float>().ToArray();   // Dispose at method end
```
Both guarantee `Dispose()`. The block form makes the disposal point visible and lets you keep the
rest of the method outside the block; the declaration form is less indented. Choose for clarity.

Returning from INSIDE a using is safe as long as the returned value doesn't still depend on the
disposed resource. Example: `.ToArray()` COPIES the data into managed memory before Dispose runs, so
returning it is fine. Returning a lazy `AsEnumerable()` (not materialized) would fail — the resource
would be disposed before the data is read.

## Gotchas
- If a class **owns** a disposable, it should implement `IDisposable` and dispose the owned resource.
- Don't dispose something you don't own (e.g., a stream handed to you by a caller who will dispose it).
- With DI, don't manually dispose services the container manages — the container handles their
  lifetime.
- Materialize (e.g., `ToArray()`) data read from a disposable BEFORE the `using` ends if you return it.
