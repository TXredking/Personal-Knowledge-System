# Personal Knowledge System Spec

## Core Idea

Build a believable prototype of a personal knowledge ingestion pipeline framed like a business tool.

The system ingests documents, processes them, stores the results, and makes the content queryable through an AI interface.

Think:

> A system where a user can add useful material, process it into searchable knowledge, and ask questions against that material later.

This project demonstrates:

- Data pipelines: ingestion -> processing -> storage
- System design: modular steps, status tracking, retries, and failure handling
- AI integration: retrieval plus LLM-generated answers
- Infra awareness: a minimal but explicit background-processing or file-storage decision
- Product thinking: a focused use case with a usable workflow

## Scope Control

This is not:

- a startup
- a polished SaaS product
- a highly scalable distributed system
- a perfect document extraction engine
- a complete personal knowledge management platform

This is:

- a believable prototype
- a clear end-to-end pipeline
- a small system with explicit engineering decisions
- a project that can explain ingestion, processing, storage, retrieval, and AI response generation

## Minimal Feature Set

The first complete version should support this flow:

1. User submits a URL.
2. System fetches and extracts readable content.
3. System stores the document and processed chunks.
4. User asks a question about the stored content.
5. System retrieves relevant chunks.
6. LLM generates an answer using those chunks as context.

After that works, add pasted text input. PDF support can wait unless there is extra time.

## System Components

### 1. Ingestion

Accept user-provided source material.

Initial inputs:

- URL
- pasted text

Later input:

- PDF upload

Responsibilities:

- accept input
- validate input
- normalize the request
- fetch or extract raw content
- create an initial document record
- track ingestion status

### 2. Processing Pipeline

Turn raw document content into useful knowledge units.

Responsibilities:

- clean extracted text
- split text into chunks
- optionally generate summaries
- generate embeddings for chunks
- mark processing status
- capture processing failures

Keep this modular. The processing step should be callable after ingestion and should not be tangled directly into request validation.

### 3. Storage

Persist documents, chunks, metadata, and AI-search support data.

Initial storage:

- SQLite or Postgres

Recommended prototype choice:

- SQLite for local speed and simplicity
- Postgres later if deployment or vector search becomes the focus

Data to store:

- document metadata
- source URL or source type
- raw content
- cleaned content
- chunks
- embeddings or embedding references
- document status
- processing timestamps
- errors where useful

### 4. Query Layer

Allow a user to ask questions against stored knowledge.

Responsibilities:

- accept a natural-language question
- embed the question
- retrieve the most relevant chunks
- send those chunks to an LLM with the question
- return an answer
- include source snippets or document references when possible

The answer should be grounded in retrieved content. If the system does not have enough context, it should say so.

### 5. Interface

Provide a minimal way to use the pipeline end to end.

Acceptable options:

- minimal web UI
- CLI
- Swagger plus simple query endpoint

Preferred prototype interface:

- minimal web UI if time allows
- otherwise API endpoints with Swagger are enough for the first pass

The interface should support:

- submitting a URL
- seeing ingestion or processing status
- asking a question
- viewing an answer and the supporting source chunks

### 6. Optional Infra Element

Add one small infrastructure element as a strong signal.

Choose one:

- Store raw files or raw extracted payloads in S3-compatible object storage.
- Run processing as async jobs using a simple queue or background worker.

Recommended prototype choice:

- async processing with a simple background worker

Why:

- It demonstrates real pipeline thinking.
- It keeps the API request fast.
- It creates a natural place for statuses, retries, and failures.
- It is easier to demo locally than S3.

## Architecture Shape

Use a simple staged pipeline:

```text
Input
  -> Ingestion
  -> Raw Document Storage
  -> Processing Job
  -> Clean Text
  -> Chunks
  -> Embeddings
  -> Retrieval
  -> LLM Answer
```

Each stage should have a clear input and output.

A document should move through statuses like:

- `received`
- `ingested`
- `processing`
- `processed`
- `failed`

For the prototype, these statuses can live directly on the document record. If processing becomes more detailed, add a separate jobs table later.

## Proposed API Surface

### `POST /ingest`

Submit a document source.

Supports:

- URL
- pasted text

Returns:

- document ID
- status
- message

### `GET /documents`

List ingested documents.

Returns:

- document ID
- title
- source type
- status
- created timestamp

### `GET /documents/{id}`

Get one document and its metadata.

Returns:

- document metadata
- processing status
- optional content preview

### `POST /documents/{id}/process`

Start or retry processing for a document.

This can be skipped if ingestion automatically queues processing.

Returns:

- document ID
- processing status

### `POST /query`

Ask a question against stored content.

Request:

```json
{
  "question": "What are the main ideas in my saved articles?",
  "documentId": 12
}
```

`documentId` can be optional later if global search is supported.

Returns:

```json
{
  "answer": "The saved material focuses on...",
  "sources": [
    {
      "documentId": 12,
      "chunkId": 41,
      "snippet": "..."
    }
  ]
}
```

## Data Model

### `Document`

Represents a submitted source.

Suggested fields:

```csharp
public class Document
{
    public int Id { get; set; }
    public string SourceType { get; set; } = ""; // "url", "text", or "pdf"
    public string? SourceUrl { get; set; }
    public string? Title { get; set; }
    public string RawContent { get; set; } = "";
    public string? CleanedContent { get; set; }
    public string Status { get; set; } = "received";
    public string? ErrorMessage { get; set; }
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime? ProcessedAtUtc { get; set; }
}
```

### `DocumentChunk`

Represents a searchable chunk of a document.

Suggested fields:

```csharp
public class DocumentChunk
{
    public int Id { get; set; }
    public int DocumentId { get; set; }
    public Document Document { get; set; } = null!;
    public int ChunkIndex { get; set; }
    public string Content { get; set; } = "";
    public string? EmbeddingJson { get; set; }
    public int TokenEstimate { get; set; }
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}
```

For the prototype, storing embeddings as JSON is acceptable. If using Postgres later, move to a vector extension or a dedicated vector store.

### Optional `ProcessingJob`

Only add this if using async processing.

Suggested fields:

```csharp
public class ProcessingJob
{
    public int Id { get; set; }
    public int DocumentId { get; set; }
    public string Status { get; set; } = "queued";
    public int Attempts { get; set; }
    public string? ErrorMessage { get; set; }
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime? StartedAtUtc { get; set; }
    public DateTime? FinishedAtUtc { get; set; }
}
```

## What To Skip For Now

Do not add in the first complete prototype:

- auth
- multi-user accounts
- polished SaaS UI
- payment or subscription logic
- advanced PDF handling
- JS-rendered browser automation
- distributed queues
- complex retry policies
- full observability stack
- fine-tuned models
- automatic knowledge graph generation

Those belong later.
