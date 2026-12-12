# Options reload: IOptions vs IOptionsSnapshot vs IOptionsMonitor

## The question
If I edit `appsettings.json` while the app is running, do my classes see the change without a restart?
The .NET host WATCHES `appsettings.json` by default (`reloadOnChange: true`) and re-reads config into
memory automatically. Whether YOUR class sees it depends on WHICH options interface you consume and
WHEN you read the value.

## The three interfaces

### IOptions<T> — frozen (resolved once)
Resolved a single time and cached for the app's lifetime (it's a singleton). Editing appsettings does
NOT affect an already-resolved `IOptions<T>`. To see the change: **restart**.
- Use for: STATIC configuration that shouldn't change at runtime (model paths, storage root, DB
  connection string).

### IOptionsSnapshot<T> — per request
Re-evaluated once per request (it's scoped). Edit appsettings, and the NEXT request sees the new
value — no restart. Cannot be used inside a singleton (it's scoped).
- Use for: config that may change and is read within request handling, where per-request freshness
  is enough.

### IOptionsMonitor<T> — live
Always-current `.CurrentValue`, plus an `OnChange` callback. Works inside singletons. Reflects an
appsettings edit immediately, no restart.
- Use for: operational config you tune in production live (log levels, feature flags, rate limits,
  thresholds).

## The subtlety: WHEN you read the value matters
Even with a reloading interface, if you copy the value ONCE in the constructor, you freeze it:
```csharp
// Frozen — reads once, ignores later reloads:
public FileStorage(IOptions<FileStorageOptions> options) {
    _basePath = options.Value.BasePath;   // copied once, in the constructor
}

// Live — reads the current value AT THE MOMENT OF USE:
public Foo(IOptionsMonitor<FooOptions> monitor) { _monitor = monitor; }
public void DoWork() {
    var limit = _monitor.CurrentValue.RateLimit;   // fresh every call
}
```
Two ingredients are needed for hot reload: a reloading interface (Snapshot/Monitor) AND reading the
value at use-time (not cached in the constructor). A singleton that caches in its constructor is
frozen regardless.

## In our project (and why restart is correct here)
Our options are STATIC INFRASTRUCTURE config:
- `FileStorage:BasePath` (where files live), `Embedding:ModelPath`/`Dimensions`/`MaxTokens` (the model
  and its traits), the DB connection string.

We use `IOptions<T>` and read `.Value` once in the constructor of singletons (`FileStorage`,
`OnnxEmbeddingGenerator`). So changing appsettings requires a RESTART — and that is the CORRECT
behavior, not a limitation:
- `OnnxEmbeddingGenerator` loads the ONNX model in its constructor (singleton). Changing `ModelPath`
  live wouldn't reload the model anyway — the session is already in native memory. Only a restart
  reloads it.
- Changing `BasePath` live would orphan old files under one path and write new ones under another —
  undesirable.

So for infrastructure config, "edit + restart" is the expected deploy-time flow.

## When we'd switch to IOptionsMonitor (future)
If we add OPERATIONAL config an operator tunes live (default `topK`, a relevance `minScore` threshold,
log verbosity), those would use `IOptionsMonitor<T>` and be read at use-time, enabling changes without
a restart. Not now (YAGNI) — hot-reloading "model path" makes no sense since the model is already
loaded.

## Gotchas
- Don't inject `IOptionsSnapshot`/`IOptionsMonitor` and then cache `.Value`/`.CurrentValue` in a field
  — that re-freezes it. Read at use-time.
- `IOptionsSnapshot` is scoped: injecting it into a singleton throws (captive dependency). Use
  `IOptionsMonitor` for singletons that need live values.
