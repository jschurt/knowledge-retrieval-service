# Architecture overview

> The single "start here" document for the whole solution. Read this first, then dive into the
> [system docs](README.md) and [concepts](concepts/README.md) as needed.

## What this service is

The **Knowledge Retrieval Service** is a .NET 9 microservice that performs the **Retrieval** half of
a RAG (Retrieval-Augmented Generation) system. It:
- ingests documents (PDF, TXT, Markdown, HTML),
- extracts and cleans their text, splits it into chunks, and turns each chunk into a vector embedding,
- answers **semantic search** queries by returning the most relevant chunks.

It does NOT generate natural-language answers — there is no LLM here. A separate consumer (see
[how it will be used](#how-it-will-be-used)) does generation. Keeping generation out of scope removes
LLM concerns (prompting, hallucination, token cost) from this service.

## How it will be used (consumer context)

Planned full solution (outside this repo): a React chat sends a user question to an LLM (Bedrock);
the LLM has MCP-server tools; one tool calls THIS service's `/search` endpoint to fetch relevant
chunks; the LLM uses those chunks as grounding to generate the answer. We are the "R"; the LLM is the
"G". This shapes our API: results carry source info (file name, page) so answers can cite sources.

## Architecture: Clean Architecture

Dependencies point inward. `Core` has zero external dependencies.

```
        Api  ──►  Application  ──►  Core  ◄──  Infrastructure.*
    (endpoints)   (use cases)   (domain)      (concrete tech)
```

- **Core** (domain): entities, value objects, enums, DTOs, the Result pattern, validation abstraction,
  and all the interfaces (contracts) the outer layers implement or consume. No external packages.
- **Application** (use cases): orchestrates the domain to fulfill features (ingest, search, process).
  Depends only on Core interfaces — never on concrete infrastructure.
- **Infrastructure.*** (adapters): concrete implementations of Core interfaces using specific
  technologies (EF Core, PdfPig, ONNX Runtime, file system). Depends on Core.
- **Api**: HTTP endpoints, dependency-injection wiring, configuration, cross-cutting concerns.

See [dependency injection & lifetimes](concepts/dependency-injection-lifetimes.md) for how the pieces
are wired and their lifetimes.

## Projects

| Project | Layer | Responsibility | Status |
|---|---|---|---|
| `...Core` | Domain | Entities, DTOs, enums, Result, interfaces, hashing, validation | Done |
| `...Application` | Application | Use cases: ingestion, search, document processor | Done |
| `...Infrastructure.Persistence` | Infra | EF Core + SQLite: DbContext, configs, repository, unit of work | Code done (migration pending) |
| `...Infrastructure.Storage.FileSystem` | Infra | `IFileStorage` on local disk | Done |
| `...Infrastructure.DocumentExtraction` | Infra | Extractors (PDF/TXT/MD/HTML), selector, cleaner, chunker | Done |
| `...Infrastructure.Embeddings.Onnx.Bert` | Infra | `IEmbeddingGenerator` (ONNX, BERT model) + `IVectorSimilarity` (cosine) | In progress |
| `...Api` | Presentation | Endpoints, DI, config, health, Swagger | Pending |

## The ingestion pipeline (write path)

```
upload file
  -> validate request
  -> compute SHA-256 file hash; dedup check (skip if identical)
  -> PROCESS: select extractor -> extract text -> clean -> chunk (per page) -> embed each chunk
     (see Embeddings explained)
  -> reject if zero chunks (e.g., scanned/image-only PDF)
  -> save file to disk (IFileStorage)
  -> persist Document + DocumentChunks (embeddings) in one transaction (Unit of Work)
  -> compensate (delete file) if the DB step fails
```
Concepts involved: [hashing](concepts/hashing-cryptographic-vs-not.md),
[tokenization](concepts/tokenization.md), [pooling](concepts/pooling.md),
[L2 normalization](concepts/l2-normalization-cosine.md).

## The search pipeline (read path)

```
query text
  -> embed the query (with the bge query prefix)
  -> compare against all stored chunk vectors by cosine similarity
  -> return the top K chunks with their source (file name, page, score)
```
Currently brute-force cosine over all vectors in memory. See
[L2 normalization & cosine](concepts/l2-normalization-cosine.md). Optional filter by document type.

## Key technology choices (quick reference)

- **.NET 9** — highest runtime the production IIS server supports without installing anything.
- **EF Core + SQLite** — model uses navigations/cascade/migrations; DB is not the bottleneck.
- **PdfPig / HtmlAgilityPack / Semantic Kernel TextChunker** — extraction & chunking (all permissive
  licenses, offline).
- **ONNX Runtime + bge-small-en-v1.5 (int8)** — local, offline embeddings (384-dim, English).
- No MediatR; explicit flow. Own Result pattern. FluentValidation behind our own abstraction.

Full rationale and consciously deferred items: [decisions log](decisions.md).

## Known limitations (documented, deferred)

- **Diagrams/flowcharts in PDFs** are not understood (text-only extraction). Future: vision model.
- **Exact model/part numbers** ("XR-4471-B") are weak under pure semantic search. Future: hybrid
  search (semantic + lexical/BM25 via SQLite FTS5).
- **Scanned/image-only PDFs** are rejected (no OCR yet).
- **English only** (bge-en). Non-English content would degrade.

See the [decisions log](decisions.md) for the full list and reasoning.
