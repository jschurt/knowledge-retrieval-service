# Discards (`_`) in C#

## What it is
A **discard** is a single underscore `_` used in place of a variable when a method HANDS you a value
you don't need. It means "I know this value exists; I'm intentionally ignoring it." Nothing is stored.

## Why it exists — you didn't ask for the value; the method insists on giving it
This is the key point (and a common confusion): a discard is NOT you returning something unused. It
happens when a method's signature FORCES a value on you. The most common case is an `out` parameter:
a method declares `out something`, and C# REQUIRES the caller to provide a slot for it — you can't
skip it. If you don't need that output, you discard it.

The method is usually generic: it offers extra outputs useful for SOME callers. Callers who don't
need them discard them.

## Example
```csharp
// This overload FORCES two out values on us: normalizedText and charsConsumed.
// We only want the ids, so we discard the other two with `_`.
IReadOnlyList<int> ids = tokenizer.EncodeToIds(
    text,
    maxTokenCount: 512,
    out _,   // normalizedText — the lowercased/normalized text; we don't need it
    out _);  // charsConsumed  — how many chars fit (useful when truncating); we don't need it
```

Without the discard you'd be forced to declare real variables you never use:
```csharp
string normalizedText;   // never used -> clutter + "unused variable" warning
int charsConsumed;       // never used
var ids = tokenizer.EncodeToIds(text, 512, out normalizedText, out charsConsumed);
```
The discard is cleaner and communicates intent: "ignored on purpose, not forgotten."

## Where discards show up
- Unwanted `out` parameters (as above) — the most common case.
- Tuple deconstruction where you want only some parts: `var (_, score) = GetPair();`
- `switch`/pattern matching: `_ =>` as the "anything else" case.
- Ignoring a returned value you must receive syntactically.

## In our project
`OnnxEmbeddingGenerator.Tokenize` calls the truncating `EncodeToIds` overload, which returns the ids
plus `normalizedText` and `charsConsumed`. We only need the ids, so the other two are discarded. Those
outputs are genuinely useful for other scenarios (e.g., mapping normalized text back, or detecting how
much was truncated) — just not ours.

## Gotchas
- A discard stores nothing — you cannot read `_` afterward.
- Use it to signal "deliberately ignored". If you MIGHT need the value, capture it in a named
  variable instead.
