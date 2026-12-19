# KnowledgeHub Project Skills

This document summarizes the technical skills and repository conventions needed to work effectively on KnowledgeHub.

## Technology Stack

- **.NET 9** with C# and ASP.NET Core Web API
- **Clean Architecture** with `Domain`, `Application`, `Infrastructure`, and `Api` projects
- **Entity Framework Core 9** with Npgsql and PostgreSQL migrations
- **pgvector** for vector embeddings and cosine-distance similarity search
- **Ollama** for local text embeddings and chat completions
- **PdfPig** for text-native PDF extraction
- **PDFtoImage**, SkiaSharp, and **Tesseract** for OCR fallback
- **Swagger/OpenAPI** for API documentation

## Architecture Skills

- Preserve the dependency direction: `Api -> Infrastructure -> Application -> Domain`.
- Keep domain entities free of infrastructure, framework, and persistence concerns.
- Define application contracts in interfaces and implement them in infrastructure.
- Keep use-case orchestration in application services.
- Keep HTTP request/response handling and dependency composition in the API project.
- Do not introduce project references in the inward direction or bypass the interface boundaries.

## RAG Pipeline

### Document ingestion

- Accept PDF and plain-text uploads.
- Extract embedded PDF text with PdfPig.
- Use Tesseract OCR for PDF pages with no meaningful embedded text.
- Chunk content with `ITextChunker`.
- Generate embeddings through `IEmbeddingService`.
- Persist documents and chunks through `IDocumentRepository`.

### Question answering

- Embed the user's question.
- Retrieve the most relevant chunks using pgvector cosine distance.
- Build a context block containing the retrieved chunk content.
- Generate an answer through `IChatService`.
- Preserve source chunk metadata in the API response.

Changes to embedding dimensions must be kept consistent across the entity, EF Core model, and embedding model configuration.

## C# and ASP.NET Core Conventions

- Use nullable reference types and explicit types or idiomatic `var` consistently with nearby code.
- Use asynchronous methods and cancellation tokens for I/O work.
- Return appropriate `BadRequest`, `Ok`, and other HTTP status responses.
- Register application and infrastructure services in `Program.cs`.
- Keep configuration in `appsettings.json` or environment-specific settings.
- Use dependency injection rather than constructing infrastructure implementations in controllers or application services.
- Avoid logging sensitive document content or user questions in production logs.

## Database and pgvector Conventions

- Use EF Core migrations for schema changes.
- The PostgreSQL database must have the `vector` extension available.
- Preserve the HNSW index and vector column configuration when changing retrieval storage.
- Test migrations against PostgreSQL with pgvector, not only with SQLite or an in-memory provider.
- Keep similarity search changes aligned with the configured embedding model's dimensions.

## Local Development

```bash
dotnet restore
dotnet run --project KnowledgeHub.Api
```

Required local services:

- PostgreSQL with the pgvector extension
- Ollama with the configured embedding and chat models
- A valid `ConnectionStrings:Postgres` setting
- Valid `Ollama:BaseUrl`, `Ollama:EmbeddingModel`, and `Ollama:ChatModel` settings

Optional OCR setup requires `tessdata/eng.traineddata` under the API project output.

## Validation

Before finalizing changes:

```bash
dotnet restore KnowledgeHub.sln
dotnet build KnowledgeHub.sln
dotnet test KnowledgeHub.sln
```

For behavior-specific changes, validate the relevant API path as well:

- Upload a plain-text or PDF document with `DocumentsController`.
- Ask a question through `QueryController`.
- Confirm the response contains grounded sources and that pgvector retrieval works.
- Verify OCR fallback separately when PDF extraction or OCR code changes.
