# Knowledge Retrieval Service

**English** | [Português](README.pt-BR.md)

A .NET 9 web API that stores documents and, optionally, makes them searchable by meaning. Embeddings are
generated **locally** with an ONNX model, so there are no external AI calls and no per-request cost.

It covers the **retrieval** half of a RAG (Retrieval-Augmented Generation) system: it finds the passages that
are relevant to a question and returns them with their source (file and page). It does **not** generate
answers. An LLM or another client can use the returned passages as context and cite them.

> Status: pilot. The core features are built and were verified against a running instance. See
> [Limitations and roadmap](#limitations-and-roadmap) before using it in production.

---

## Features

- **Document repository**: upload, list, download, replace and delete files of any non-executable format
  (executables and scripts such as `.exe`, `.ps1` and `.js` are blocked). Maximum size is configurable
  (50 MB by default).
- **Optional indexing**: each upload chooses whether to only store the file or to also index it.
  A stored document can be indexed later, and an indexed one can be removed from search without deleting
  the file. Indexable formats are PDF, TXT, Markdown and HTML.
- **Semantic search**: the query and the document chunks are compared by meaning (cosine similarity over
  384-dimension embeddings). Results include the file name and the page number, so the source can be cited.
- **Indexing can be switched off for the whole service**: the embedding model is then not loaded. Storage,
  listing and download keep working, and the operations that need the model answer `501` with a clear message.
  `GET /api/capabilities` tells clients which mode is on.
- **Embedding model tracking**: every indexed document records which model produced its vectors. After a model
  change, documents indexed with the old model are left out of search (vectors from different models are not
  comparable) and a warning is logged at startup.
- **Visibility labels**: documents can carry labels (for example `staff`), and callers say which labels they
  may see. This filters list, detail, download and search. Documents without labels are visible to everyone.
  This is a convenience filter, not a security barrier.
- **Partial metadata updates** (`PATCH`): change the description, type or labels without uploading the file again.
- **Open PDFs in the browser**: `?inline=true` on the download URL displays a PDF instead of downloading it
  (useful for citation links such as `.../file?inline=true#page=12`).
- Duplicate detection by content hash (SHA-256), consistent RFC 7807 error responses, API key protection,
  CORS for browser clients, and Swagger UI with the API documentation.

---

## Architecture

The solution follows Clean Architecture. The domain (`Core`) has no external dependencies. Each infrastructure
concern lives in its own project, so an implementation can be replaced or removed without touching the rest
(for example a future `Storage.S3` next to `Storage.FileSystem`).

```mermaid
flowchart LR
    Api["Api<br/>minimal API, Swagger, DI"] --> Application
    Api --> Infra
    Application["Application<br/>use cases, validation"] --> Core["Core<br/>entities, contracts, Result"]
    subgraph Infra["Infrastructure"]
        Persistence["Persistence<br/>EF Core + SQLite"]
        Storage["Storage.FileSystem"]
        Extraction["DocumentExtraction<br/>PdfPig, HtmlAgilityPack, chunking"]
        Onnx["Embeddings.Onnx.Bert<br/>ONNX Runtime, BERT tokenizer"]
        Disabled["Embeddings.Disabled<br/>used when indexing is off"]
    end
    Infra --> Core
```

| Project | Responsibility |
|---|---|
| `Api` | Endpoints, API key filter, error handling, CORS, Swagger, composition root |
| `Application` | Use cases (ingestion, indexing, search, management), validation (FluentValidation), vector similarity |
| `Core` | Entities, DTOs, interfaces, `Result` pattern, label normalization, file hashing |
| `Infrastructure.Persistence` | EF Core `DbContext`, mappings, repository, migrations, visibility query filter |
| `Infrastructure.Storage.FileSystem` | Physical files on local disk |
| `Infrastructure.DocumentExtraction` | Text extraction (PDF, TXT, MD, HTML), cleaning and chunking |
| `Infrastructure.Embeddings.Onnx.Bert` | Local embeddings with `bge-small-en-v1.5` (int8) on ONNX Runtime |
| `Infrastructure.Embeddings.Disabled` | Stand-in generator registered when indexing is switched off |

### Indexing pipeline

```mermaid
flowchart LR
    A[Upload] --> B{Index?}
    B -- no --> S[Store file + metadata]
    B -- yes --> C[Extract text per page] --> D[Clean] --> E[Chunk] --> F[Embed locally] --> S2[Store file + metadata + chunks]
```

Search embeds the query with the same model, compares it with the stored chunk vectors of the documents the caller
may see, and returns the top results ordered by score.

---

## Tech stack

.NET 9 · ASP.NET Core minimal APIs · EF Core with SQLite · ONNX Runtime · Microsoft.ML.Tokenizers ·
`System.Numerics.Tensors` (SIMD dot product) · PdfPig · HtmlAgilityPack · Semantic Kernel text chunker ·
FluentValidation · Swashbuckle

---

## Getting started

### Prerequisites

- [.NET 9 SDK](https://dotnet.microsoft.com/download/dotnet/9.0)
- About 35 MB of disk space for the model weights (only if you enable indexing)

### 1. Get the model weights (only needed for indexing and search)

The weights are not in the repository because they are large binaries. The small tokenizer and configuration files
are included. From the repository root (PowerShell):

```powershell
$base = "https://huggingface.co/onnx-community/bge-small-en-v1.5-ONNX/resolve/main"
$dest = "models/bge-small-en-v1.5"
Invoke-WebRequest "$base/onnx/model_quantized.onnx"      -OutFile "$dest/onnx/model_quantized.onnx"      -UseBasicParsing
Invoke-WebRequest "$base/onnx/model_quantized.onnx_data" -OutFile "$dest/onnx/model_quantized.onnx_data" -UseBasicParsing
```

See [models/README.md](models/README.md) for details.

### 2. Choose the mode

In `WO.RAG.KnowledgeRetrieval/src/WO.RAG.KnowledgeRetrieval.Api/appsettings.json`:

```json
"Indexing": { "Enabled": true }
```

- `true`: the model is loaded at startup, and indexing and search are available (requires step 1).
- `false`: storage only. The model is not loaded and is not needed.

The value must be set explicitly: if it is missing, the service refuses to start.

### 3. Run

```bash
cd WO.RAG.KnowledgeRetrieval
dotnet run --project src/WO.RAG.KnowledgeRetrieval.Api --launch-profile https
```

The database is created automatically on the first run (EF Core migrations are applied at startup).

Open the Swagger UI at **https://localhost:7253/swagger**, click **Authorize** and paste the development API key
`dev-local-key-change-me`.

---

## Usage examples

Upload a PDF, index it and label it:

```bash
curl -X POST https://localhost:7253/api/documents/upload \
  -H "X-Api-Key: dev-local-key-change-me" \
  -F "file=@manual.pdf" \
  -F "type=1" \
  -F "description=Operations manual" \
  -F "indexDocumentForSearch=true" \
  -F "visibilityLabels=staff,general"
```

Search as a caller that may see the `staff` label:

```bash
curl -X POST https://localhost:7253/api/documents/search \
  -H "X-Api-Key: dev-local-key-change-me" \
  -H "X-Visibility-Labels: staff" \
  -H "Content-Type: application/json" \
  -d '{"query": "How do I print a shipping label?", "topK": 5}'
```

Each result carries the chunk text, its score, the file name, the page number and the document id.

---

## API overview

All endpoints except `/health` require the `X-Api-Key` header.

| Method | Route | Description |
|---|---|---|
| `GET` | `/health` | Liveness check (public) |
| `GET` | `/api/capabilities` | Which optional capabilities are on (`indexingEnabled`) |
| `GET` | `/api/documents` | List documents (metadata, indexing status, labels) |
| `GET` | `/api/documents/{id}` | One document's metadata |
| `GET` | `/api/documents/{id}/file` | Download the file (`?inline=true` shows a PDF in the browser) |
| `POST` | `/api/documents/upload` | Upload a file (multipart form), optionally index it |
| `PUT` | `/api/documents/{id}` | Replace the file of an existing document |
| `PATCH` | `/api/documents/{id}` | Change description, type and/or labels (JSON, partial update) |
| `DELETE` | `/api/documents/{id}` | Delete the document, its chunks, labels and file |
| `POST` | `/api/documents/{id}/index` | Index a stored document |
| `DELETE` | `/api/documents/{id}/index` | Remove a document from search (the file is kept) |
| `POST` | `/api/documents/search` | Semantic search |

**Visibility header** (`X-Visibility-Labels`, optional, on list, detail, download and search):

| Header | The caller sees |
|---|---|
| absent | every document |
| empty | only documents without labels |
| `staff,general` | documents without labels, plus documents with at least one of these labels |

Errors use [RFC 7807](https://datatracker.ietf.org/doc/html/rfc7807) Problem Details: `400` validation,
`401` missing or wrong API key, `404` not found (or not visible), `409` conflicting content, `501` indexing disabled.

---

## Configuration

| Key | Default | Meaning |
|---|---|---|
| `Indexing:Enabled` | must be set | Turns indexing and search on or off for the whole service |
| `Embedding:ModelPath` / `VocabPath` | `models/bge-small-en-v1.5/...` | Model files, relative to the app folder (absolute paths also work) |
| `Embedding:ModelId` | `bge-small-en-v1.5-int8` | Stored with each indexed document. Change it whenever the model files change |
| `Upload:MaxFileSizeBytes` | `52428800` (50 MB) | Maximum upload size. The web server limit follows it automatically |
| `FileStorage:BasePath` | `storage` | Folder for the stored files |
| `ConnectionStrings:Default` | `Data Source=knowledge-retrieval.db` | SQLite database |
| `ApiKey:Key` | development key | API key expected in `X-Api-Key` |
| `Cors:AllowedOrigins` | `["*"]` (any origin) | Browser origins allowed to call the API. `"*"` allows any origin; list specific origins to restrict |

Configuration is read once at startup: restart the service after changing it.

---

## Design decisions

Every significant decision, with the alternatives that were considered and why they were rejected, is recorded in
[docs/decisions.md](docs/decisions.md). Short explanations of the concepts used (embeddings, pooling, tokenization,
cosine similarity, dependency injection lifetimes and more) are in [docs/concepts](docs/concepts).

A few examples:

- **Local embeddings with ONNX Runtime** instead of a hosted API: no data leaves the server and there is no
  per-request cost. The int8 model was chosen because it is about a quarter of the size of the full-precision one.
- **`bge-small-en-v1.5` over `all-MiniLM-L6-v2`**: MiniLM silently truncates input at 256 tokens, shorter than
  the chunks this service produces.
- **Storing and indexing are separate capabilities**, so the service is useful as a plain document repository
  and indexing can be switched off without breaking anything.
- **The visibility rule is implemented once** in the persistence layer and applied before ranking, so a hidden
  document never takes a slot in the top results.

---

## Limitations and roadmap

- **No user authentication.** Endpoints are protected by a shared API key, which must not be shipped to a browser.
  User authentication with roles is the main missing piece for production.
- **Visibility labels come from the caller**, so they are a convenience filter, not access control.
- **No automated tests yet.**
- **Semantic search only.** Exact identifiers such as part numbers match poorly. Hybrid search (semantic plus
  keyword/BM25, combined with Reciprocal Rank Fusion) is the planned improvement.
- **Brute-force search**: every visible chunk vector is loaded and compared on each query. That is fine for
  thousands of chunks. Larger volumes need caching or a vector index.
- **No OCR**: scanned, image-only PDFs have no extractable text and cannot be indexed (they can still be stored).
- **English-only model.**
- **Two simultaneous index requests for the same document** can create duplicate chunks (known gap).
- **IIS hosting**: the upload limit also has to be raised in `web.config` (`maxAllowedContentLength`).

---

## License

Not defined yet.
