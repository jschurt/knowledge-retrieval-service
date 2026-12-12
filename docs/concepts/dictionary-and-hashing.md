# Dictionary and hashing

## What it is
A hash map (in .NET: `Dictionary<TKey, TValue>`) is a collection that finds a value by its key in
roughly **constant time** — the cost does not grow with the number of items. It achieves this with
**hashing**: instead of searching for an item, it *computes* where the item lives.

## Why it matters
Searching a list of N items linearly costs up to N comparisons. With 1 million items that is up to 1
million steps. A hash map turns that into "compute an address, go straight there" — about the same
effort for 1 item or 1 million.

## How it works (the mechanism)
1. A **hash function** turns the key into a big integer (`key.GetHashCode()`).
2. That integer is squeezed into the number of "buckets" the dictionary has: `index = hash % buckets`.
3. The pair is stored in that bucket.
4. Lookup repeats the calc, goes straight to the bucket, and returns the value.

### Collisions
Two keys can land in the same bucket in two ways:
- **Bucket collision (common):** different hashes, same `% buckets` remainder. Frequent and normal.
- **Hash collision (rarer):** literally the same `GetHashCode()`.

Either way, the bucket holds a short list; the dictionary walks it, comparing the stored hash-int
first (cheap) and only calling `Equals` (compares the actual key) when hashes match. Buckets stay
short because the dictionary grows (roughly doubles its buckets and redistributes) as it fills, so
lookups stay ~O(1) in practice.

## Example
```csharp
var vocab = new Dictionary<string, int>();
vocab["compressor"] = 17953;   // insert: computes hash, picks bucket, stores
int id = vocab["compressor"];  // lookup: same hash -> same bucket -> returns 17953
```
You never compute the hash yourself; `Dictionary` calls `GetHashCode()` internally.

### A real hash collision (for intuition)
Using a classic polynomial string hash `h = 31*first + second`, the strings `"Aa"` and `"BB"` both
hash to 2112 (`31*65+97 = 31*66+66`). Different strings, same hash — but `Equals` still tells them
apart, so the dictionary never returns the wrong value.

## In our project
The BERT tokenizer reads `vocab.txt` once and builds a `token -> id` hash map in memory, so mapping a
token to its id is instant regardless of the 30,522-entry vocabulary size.

## Gotchas
- If your key is a **custom class**, the default `GetHashCode`/`Equals` compare by **identity**, not
  contents — two "equal" objects won't match as keys. Use a [record](record-types.md) or override both.
- `GetHashCode` is for in-memory lookup ONLY. It is NOT stable across runs and NOT for security — see
  [hashing: cryptographic vs non-cryptographic](hashing-cryptographic-vs-not.md).
