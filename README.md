# KnowledgeHub

A fully local Retrieval-Augmented Generation (RAG) platform built in .NET 9, using Clean Architecture. Upload documents, and ask questions grounded in their content — no data ever leaves your machine.

- **LLM & embeddings:** [Ollama](https://ollama.com), running locally
- **Vector storage:** PostgreSQL + [pgvector](https://github.com/pgvector/pgvector), with HNSW indexing
- **Document ingestion:** [PdfPig](https://github.com/UglyToad/PdfPig) for text-native PDFs, with a [Tesseract](https://github.com/tesseract-ocr/tesseract) OCR fallback for scanned/image-based pages

## Architecture

Clean Architecture, four projects, dependencies pointing inward:

```
Api  →  Infrastructure  →  Application  →  Domain
```

```
KnowledgeHub/
├── KnowledgeHub.sln
└── src/
    ├── KnowledgeHub.Domain/          # Document, DocumentChunk entities
    ├── KnowledgeHub.Application/     # Interfaces + ingest/query orchestration
    ├── KnowledgeHub.Infrastructure/  # EF Core + pgvector, Ollama clients, chunker, OCR
    └── KnowledgeHub.Api/             # ASP.NET Core Web API (upload + query endpoints)
```

- **Domain** — no project references. Only depends on the `Pgvector` package for the `Vector` type.
- **Application** — defines `IEmbeddingService`, `IChatService`, `ITextChunker`, `IDocumentRepository`; orchestrates the ingest and query pipelines.
- **Infrastructure** — implements those interfaces: EF Core + pgvector persistence, raw-HTTP Ollama clients, a word-count chunker.
- **Api** — wires everything together in `Program.cs`, exposes HTTP endpoints, handles PDF text/OCR extraction.

## How it works

**Ingest:** `DocumentsController` extracts text from the uploaded file (PdfPig first; falls back to Tesseract OCR on pages with little/no embedded text) → `DocumentIngestionService` chunks it (~220 words, 40-word overlap) → embeds each chunk via Ollama → stores chunks + vectors in a `vector(768)` pgvector column, indexed with HNSW for fast approximate nearest-neighbor search.

**Query:** `RagQueryService` embeds the question → `DocumentRepository` runs a cosine-distance search (`<=>` operator) to retrieve the top-k most relevant chunks → builds a numbered context block → asks Ollama's chat model to answer using only that context, citing sources.

## Prerequisites

1. **.NET 9 SDK**
2. **PostgreSQL** with the **pgvector** extension installed (see [Setup](#setup) below — the extension must be present on the server before the app can create it)
3. **Ollama**, running locally with two models pulled:
   ```bash
   ollama pull nomic-embed-text
   ollama pull llama3.1
   ```
   On CPU-only hardware, consider a smaller chat model instead: `ollama pull llama3.2:3b`

## Setup

### 1. Clone and restore

```bash
git clone <your-repo-url>
cd KnowledgeHub
dotnet restore
```

### 2. Install pgvector on your PostgreSQL server

If you're running Postgres via Docker, use an image with pgvector pre-built in:
```bash
docker run -d --name kh-postgres -e POSTGRES_PASSWORD=postgres \
  -e POSTGRES_DB=knowledgehub -p 5432:5432 pgvector/pgvector:pg17
```

If you're running a **local (non-Docker) Postgres install**, the extension has to be installed into your Postgres instance first — see [pgvector's Windows build instructions](https://github.com/pgvector/pgvector#windows) or grab a precompiled release for your Postgres version. Verify it's available before continuing:
```sql
SELECT * FROM pg_available_extensions WHERE name = 'vector';
```

### 3. Configure `appsettings.json`

In `src/KnowledgeHub.Api/appsettings.json`:
```json
{
  "ConnectionStrings": {
    "Postgres": "Host=localhost;Port=5432;Database=knowledgehub;Username=postgres;Password=postgres"
  },
  "Ollama": {
    "BaseUrl": "http://localhost:11434",
    "EmbeddingModel": "nomic-embed-text",
    "ChatModel": "llama3.1"
  }
}
```

### 4. Run the migration

**Via CLI:**
```bash
dotnet tool install --global dotnet-ef   # one-time
dotnet ef migrations add InitialCreate --project src/KnowledgeHub.Infrastructure --startup-project src/KnowledgeHub.Api
dotnet ef database update --project src/KnowledgeHub.Infrastructure --startup-project src/KnowledgeHub.Api
```

**Via Visual Studio Package Manager Console** (set Default project to `KnowledgeHub.Infrastructure`):
```powershell
Add-Migration InitialCreate -StartupProject KnowledgeHub.Api
Update-Database -StartupProject KnowledgeHub.Api
```

This creates the `vector` extension, the `Documents` and `DocumentChunks` tables, the foreign key, and the HNSW index.

### 5. Set up OCR (optional, only needed for scanned/image-based PDFs)

```bash
dotnet add src/KnowledgeHub.Api package Tesseract
dotnet add src/KnowledgeHub.Api package PDFtoImage
```

Download `eng.traineddata` from [tessdata_best](https://github.com/tesseract-ocr/tessdata_best) (better accuracy) or [tessdata_fast](https://github.com/tesseract-ocr/tessdata_fast) (faster) and place it at:
```
src/KnowledgeHub.Api/tessdata/eng.traineddata
```

### 6. Run

```bash
dotnet run --project src/KnowledgeHub.Api
```

Swagger UI is available at `https://localhost:{port}/swagger` in development.

> **Note:** if running under IIS/IIS Express, `maxAllowedContentLength` in `web.config` also needs to match your desired upload size limit — IIS enforces its own cap independently of the app's `[RequestSizeLimit]` attribute. For local dev, switching the launch profile to `https`/`http` (Kestrel directly) avoids this entirely.

## Using it

**Upload a document** (PDF or plain text):
```bash
curl -F "file=@your-file.pdf" https://localhost:{port}/api/documents/upload
```
```json
{
  "documentId": "66fee28f-a0a4-48bc-9e78-967f40cddc51",
  "fileName": "your-file.pdf",
  "chunkCount": 3
}
```

**Ask a question:**
```bash
curl -X POST https://localhost:{port}/api/query \
  -H "Content-Type: application/json" \
  -d '{"question": "What does the document say about X?", "topK": 5}'
```
```json
{
  "answer": "...",
  "sources": [
    {
      "chunkId": "...",
      "sourceFileName": "your-file.pdf",
      "chunkIndex": 0,
      "content": "...",
      "similarityScore": 0.9057
    }
  ]
}
```

The response always includes the exact chunks the answer was grounded in, with similarity scores, so you can verify it isn't hallucinating.

## Configuration reference

| Setting | Description |
|---|---|
| `ConnectionStrings:Postgres` | Standard Npgsql connection string |
| `Ollama:BaseUrl` | Default `http://localhost:11434`. Change if Ollama runs on a different port, host, or inside Docker |
| `Ollama:EmbeddingModel` | Must match a model you've pulled. Dimension count must match `AppDbContext.EmbeddingDimensions` (768 for `nomic-embed-text`, 1024 for `mxbai-embed-large`) |
| `Ollama:ChatModel` | Any Ollama chat-capable model |

## Troubleshooting

**`extension "vector" is not available`** — pgvector isn't installed on the Postgres server itself (different from having the NuGet package). See [step 2](#2-install-pgvector-on-your-postgresql-server) above.

**`Could not load type ... from assembly Microsoft.OpenApi`** — version mismatch between Swashbuckle and a transitively-referenced Microsoft.OpenApi v2. Remove any `Microsoft.AspNetCore.OpenApi` package reference from `KnowledgeHub.Api.csproj`, or upgrade `Swashbuckle.AspNetCore` to v10+.

**Ollama `404 Not Found`** — usually a model name mismatch. Run `ollama list` and confirm it matches `Ollama:ChatModel`/`Ollama:EmbeddingModel` exactly, including any `:tag` suffix.

**`TaskCanceledException` / `HttpClient.Timeout`** — Ollama took longer than the configured timeout, usually because it's running on CPU rather than GPU, or the model was cold (unloaded from memory). Check with `ollama ps`; consider `OLLAMA_KEEP_ALIVE=30m` and/or a smaller model.

**OCR output looks garbled** — Tesseract struggles with stylized/handwritten fonts, colored highlights, and non-standard bullet symbols (★, ✓). Raising render DPI to 300+, converting to grayscale before OCR, and using `tessdata_best` all help, but heavily stylized source material has a real accuracy ceiling with Tesseract — a cloud document-AI service will do meaningfully better if that's a frequent case for you.

## Known limitations / next steps

- Chunking is naive (word-count based) — a sentence/paragraph-aware chunker would preserve context better across chunk boundaries.
- No relevance threshold on retrieval — low-similarity chunks can still be returned if not enough better matches exist, which can pull irrelevant content into the generation context.
- Ollama is called via raw HTTP rather than Semantic Kernel, to keep the dependency surface small. `IEmbeddingService`/`IChatService` are swappable if you want SK's abstractions later.
- Document upload is synchronous — large/image-heavy PDFs block the request until OCR, chunking, and embedding all complete. A background-job pattern (`202 Accepted` + status polling) would improve perceived responsiveness.
- No authentication, rate limiting, or streaming responses yet.



