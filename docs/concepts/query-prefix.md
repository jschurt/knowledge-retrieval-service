# Query prefix (instruction prefix)

## What it is
A **fixed piece of text glued to the FRONT** of the text before embedding it. No internal mechanics —
it is plain string concatenation. For bge the prefix is:
```
Represent this sentence for searching relevant passages: 
```
So when embedding a search query, instead of embedding `"how to install the compressor"`, you embed:
```
Represent this sentence for searching relevant passages: how to install the compressor
```

## Why it exists
The bge model was TRAINED this way: during training, search QUERIES came with this prefix and indexed
DOCUMENTS came with NO prefix. The model learned to treat the two roles differently:
- text starting with "Represent this sentence..." = a QUERY (a search).
- text with no prefix = CONTENT (a document/passage).
This helps the model place a query and its relevant passages CLOSE together in vector space, even when
the question and the answer use different words. The prefix is a hint about the text's role.

## The rule (bge)
- **Search query** -> WITH prefix.
- **Indexed passage** -> NO prefix.
(Confirmed from the official BAAI/bge-small-en-v1.5 model card.)

## Why it must be exact
Because the model was trained with THAT exact string, it expects that exact string. A typo
("Represent the sentence...") or a missing colon breaks the learned pattern and DEGRADES search
quality silently — no error, just worse results. That's why we pin it from the source rather than
guessing.

## How it maps to our interface (why two methods exist)
The `IEmbeddingGenerator` interface has two methods precisely because bge needs asymmetric treatment:
```
GenerateForIndexingAsync(texts)   -> DOCUMENTS -> NO prefix (embed as-is)
GenerateForSearchAsync(query)     -> SEARCH    -> prepend the prefix, then embed
```
The prefix is hidden inside `GenerateForSearchAsync`; callers just pass the raw query. The prefix is
NEVER stored anywhere — it is only added transiently when producing the query's vector.

## Example (full flow)
```
INDEXING (a document chunk):
  chunk: "The compressor must be installed with the power off."
  -> NO prefix -> embed directly -> vector stored in the DB

SEARCH (a query):
  user searches: "how to install the compressor"
  -> GenerateForSearchAsync prepends the prefix:
     "Represent this sentence for searching relevant passages: how to install the compressor"
  -> embed -> query vector
  -> compare (cosine) against stored chunk vectors -> finds the chunk above
```
Note the asymmetry: the chunk is embedded WITHOUT the prefix (indexing), the query WITH it (search).
Intentional — it mirrors how bge was trained.

## In our project
Stored in `EmbeddingOptions.QueryPrefix` (configurable, confirmed verbatim from the model card).
`GenerateForSearchAsync` prepends it; `GenerateForIndexingAsync` does not.

## Gotchas
- Prefix is model-specific: bge uses this one; all-MiniLM uses none; e5 uses "query:" / "passage:".
  Change the model -> re-check the prefix rule.
- Never persist the prefixed text; it's only for producing the query vector.
