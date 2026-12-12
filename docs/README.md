# Knowledge Retrieval Service — documentation

Start here. This service is the "R" (Retrieval) of a RAG pipeline: it ingests documents
(PDF/TXT/MD/HTML), turns them into searchable vector embeddings, and answers semantic search
queries. It does NOT generate answers (no LLM); a separate consumer does that.

## How this documentation is organized

We follow a layered approach so that no reader is assumed to already know a hidden detail:

- **System docs** — explain OUR solution: how a specific part works and why it was built that way.
- **Concept docs** (`concepts/`) — explain the underlying, reusable BUILDING BLOCKS from scratch,
  each in its own file with examples. System docs LINK to these instead of re-explaining them, so a
  concept is explained once and referenced everywhere.
- **Decisions log** — the running record of architectural decisions and consciously deferred items.

Rule of thumb: a generic/reusable idea (hashing, IDisposable, dependency injection) lives in
`concepts/`; a detail specific to our system (why bge uses CLS pooling) is explained inline in the
relevant system doc.

## Index

### Overview
- [Architecture overview](architecture-overview.md) — the whole solution: projects, layers, flow.
- [RAG overview](concepts/rag-overview.md) — new to RAG? Start here for the end-to-end concept.
- [Decisions log](decisions.md) — what we decided and why; deferred items.

### System docs (how our parts work)
- [Embeddings explained](embeddings-explained.md) — text -> vector, the ONNX pipeline.

### Concepts (building blocks, from scratch)
See [concepts/README.md](concepts/README.md) for the full glossary index.

## Audience

Written for a capable developer who may not know the specific concept in play. It does not teach the
C# language itself, but it DOES explain modern/less-common features and CS fundamentals when they
appear (e.g., records, hashing, IDisposable), because "obvious to some" is "a hidden gap" to others.
