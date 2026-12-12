# Hashing: cryptographic vs non-cryptographic

Both turn data into a number, but they are built for opposite goals. Confusing them causes real bugs.

## Non-cryptographic hash (`GetHashCode`)
- **Goal:** be fast and spread keys across buckets. That's it.
- **Not deterministic across runs:** modern .NET can randomize string hashing with a per-process
  **seed** (to defend against "hash flooding" — an attacker crafting many keys that collide into one
  bucket to degrade O(1) into O(n)). So `"abc".GetHashCode()` may differ between two runs.
- **Collisions are easy** and tolerated (`Equals` resolves them). 32-bit output.
- **Use for:** in-memory `Dictionary`/`HashSet` lookup, within a single run. Never persist it.

## Cryptographic hash (SHA-256)
- **Goal:** stable, universal identity + security. Speed is secondary.
- **Deterministic and universal:** the same input ALWAYS yields the same 256-bit output — today,
  tomorrow, any machine, any language. No seed, no randomness.
- **Collision-resistant:** finding two different inputs with the same SHA-256 is computationally
  infeasible (the output space ~10^77 is near the number of atoms in the observable universe).
  Collisions exist in theory (infinite inputs, finite outputs) but are unreachable in practice.
- **Use for:** content identity, deduplication, integrity, signatures.

## Example
```csharp
// Non-crypto: organize in memory (value changes across runs; do not store it)
int bucketHint = "manual.pdf".GetHashCode();

// Crypto: stable identity of file CONTENT (same bytes -> same hash, forever)
using var sha = System.Security.Cryptography.SHA256.Create();
byte[] hash = sha.ComputeHash(fileBytes);
string hex = Convert.ToHexString(hash);   // e.g., "4F3A..." — safe to store & compare later
```

## In our project
- `Document.FileHash` uses **SHA-256** to deduplicate uploads: re-uploading the same PDF yields the
  same hash, so we recognize the duplicate and skip reprocessing. This requires determinism across
  runs — `GetHashCode` would fail here because its value can change between runs.
- `Dictionary` (e.g., the tokenizer vocab) uses non-crypto hashing for fast in-memory lookup.

## Gotchas
- "Deduplicate by SHA-256" means **byte-identical**. A PDF re-saved with different metadata has
  different bytes -> different hash -> not seen as a duplicate. That's expected, not a bug.
- Crypto hashes age: SHA-1 was broken (collisions forged in 2017). Use SHA-256+, not SHA-1/MD5.
