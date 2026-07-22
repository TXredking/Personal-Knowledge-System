# Personal Knowledge System

This is a prototype personal knowledge ingestion system. The goal is to show the first pieces of an AI/RAG-style pipeline: accept useful source material, extract readable text, store it, and later make it queryable through retrieval and an LLM.

The project is intentionally scoped as a believable engineering prototype rather than a polished product.

## Current State

Implemented today:

- .NET Web API backend
- Next.js frontend shell
- Postgres database via Docker Compose
- EF Core database access
- `GET /health` endpoint
- `POST /ingest` endpoint
- URL ingestion
- pasted text ingestion
- basic HTML text/title extraction
- document persistence
- ingestion endpoint tests

Not implemented yet:

- document chunking
- embeddings
- semantic retrieval
- LLM answer generation
- document list/detail endpoints
- background processing
- full frontend ingestion/query workflow

## Architecture

Current request flow:

```text
Client
  -> ASP.NET Core controller
  -> request validation
  -> ingestion service
  -> HTML/text normalization
  -> EF Core DbContext
  -> Postgres
```

The backend is organized into a few simple layers:

- `Controllers`: API endpoints and HTTP request/response handling.
- `DTOs`: request and response shapes used at the API boundary.
- `Services`: ingestion and extraction logic that should not live directly in controllers.
- `Models`: persisted domain objects, currently just `Document`.
- `Data`: EF Core database context.
- `Migrations`: EF Core schema history.

## Backend

The backend lives in `backend/API`.

Important files:

- `Program.cs`: application startup, dependency injection, CORS, OpenAPI, controllers, and database setup.
- `Controllers/HealthController.cs`: simple health check endpoint.
- `Controllers/IngestController.cs`: accepts URL/text ingestion requests and stores documents.
- `Services/IngestionService.cs`: fetches URLs and normalizes pasted text.
- `Services/HtmlExtractor.cs`: extracts text and page title from HTML.
- `Models/Document.cs`: database model for submitted knowledge sources.
- `Data/AppDbContext.cs`: EF Core database context.

Supported ingestion requests:

```json
{
  "type": "url",
  "url": "https://example.com/article"
}
```

```json
{
  "type": "text",
  "text": "Some pasted content to store."
}
```

Successful responses include the stored document ID:

```json
{
  "documentId": 1,
  "status": "ingested",
  "message": "Document ingested successfully."
}
```

## Frontend

The frontend lives in `frontend`.

It is currently a minimal Next.js app that checks the backend health endpoint and displays the API status. The richer workflow for submitting content and asking questions is planned but not built yet.

## Database

The local database is Postgres, defined in `docker-compose.yml`.

Expected environment variables are stored outside the README in `.env`:

- `POSTGRES_USER`
- `POSTGRES_PASSWORD`
- `POSTGRES_DB`

The API reads its database connection string from configuration under:

```json
{
  "ConnectionStrings": {
    "Default": "..."
  }
}
```

## Tests

Backend tests live in `backend/API.Tests`.

The ingestion tests use ASP.NET Core's `WebApplicationFactory` to run the API in test mode. They replace Postgres with an in-memory EF Core database and replace the real ingestion service with a fake, so tests do not make real HTTP calls.

Run tests from the backend solution directory:

```bash
cd backend
dotnet test
```

## Intended Next Milestones

1. Add document listing and detail endpoints.
2. Add a processing step that cleans and chunks stored documents.
3. Store document chunks.
4. Add retrieval over chunks, starting with keyword search if needed.
5. Add embeddings and semantic search.
6. Add a query endpoint that returns an LLM answer with supporting source chunks.
7. Expand the frontend into a usable ingestion and query interface.
