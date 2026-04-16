# Personal Knowledge System — Test Plan

## Philosophy

Tests in this project follow a simple rule: test logic that can silently break, skip logic that is trivially obvious or only verifiable end-to-end.

Three layers are used:

- **Unit** — pure functions with no dependencies, tested directly. Fast, no I/O.
- **Controller** — HTTP layer tested via `WebApplicationFactory` with in-memory DB and fake services. Covers request/response contracts and validation without hitting real infrastructure.
- **Manual** — flows that require real external calls (live URLs, LLM responses, vector search). Documented here but not automated.

Integration tests against a real DB and end-to-end tests are deferred until the pipeline is complete enough to justify the setup cost.

---

## Test Project

**Location:** `backend/API.Tests/`
**Framework:** xUnit
**Run:** `dotnet test` from `backend/`

Dependencies:
- `Microsoft.AspNetCore.Mvc.Testing` — in-process HTTP testing
- `Microsoft.EntityFrameworkCore.InMemory` — DB substitute in controller tests

---

## Current Tests

### `HtmlExtractorTests` — Unit

Tests `API.Services.HtmlExtractor` directly. The class is `internal`; the API project exposes it via `[InternalsVisibleTo("API.Tests")]`.

| Test | What it checks |
|---|---|
| `ExtractText_ReturnsVisibleText` | Basic text is extracted from a `<p>` tag |
| `ExtractText_StripsScriptTags` | `<script>` content does not appear in output |
| `ExtractText_StripsStyleTags` | `<style>` content does not appear in output |
| `ExtractText_DecodesHtmlEntities` | `&eacute;` → `é`, `&amp;` → `&` |
| `ExtractText_CollapsesWhitespace` | Multiple spaces and newlines collapse to a single space |
| `ExtractText_ReturnsEmpty_WhenBodyIsEmpty` | Empty body returns empty string, not null |
| `ExtractTitle_ReturnsTitle_WhenPresent` | `<title>` content is returned |
| `ExtractTitle_ReturnsNull_WhenTitleMissing` | Returns null when no `<title>` tag exists |
| `ExtractTitle_TrimsWhitespace` | Leading/trailing whitespace stripped from title |

---

### `IngestControllerTests` — Controller

Tests `POST /ingest` via `WebApplicationFactory`. Each test gets its own in-memory DB instance. `IngestionService` is replaced with `FakeIngestionService` so no real HTTP calls are made.

#### Validation

| Test | Input | Expected |
|---|---|---|
| `Post_ReturnsBadRequest_WhenTypeIsMissing` | `{ type: "" }` | `400` |
| `Post_ReturnsBadRequest_WhenTypeIsUnknown` | `{ type: "pdf" }` | `400` |
| `Post_ReturnsBadRequest_WhenTypeIsUrl_AndUrlIsMissing` | `{ type: "url" }` | `400` |
| `Post_ReturnsBadRequest_WhenTypeIsUrl_AndUrlIsNotAbsolute` | `{ type: "url", url: "not-a-url" }` | `400` |
| `Post_ReturnsBadRequest_WhenTypeIsText_AndTextIsMissing` | `{ type: "text" }` | `400` |
| `Post_ReturnsBadRequest_WhenTypeIsText_AndTextIsWhitespaceOnly` | `{ type: "text", text: "   " }` | `400` |

#### Happy Path

| Test | Input | Expected |
|---|---|---|
| `Post_ReturnsOk_WithDocumentId_WhenTextIsValid` | `{ type: "text", text: "Some useful content." }` | `200`, `status: "ingested"`, `documentId > 0` |
| `Post_ReturnsOk_WithDocumentId_WhenUrlIsValid` | `{ type: "url", url: "https://example.com/article" }` | `200`, `status: "ingested"`, `documentId > 0` |

---

## Planned Tests (not yet written)

Tests to add as each milestone is implemented. Each section maps to the corresponding build phase.

---

### Milestone 2: Processing

#### `ProcessingServiceTests` — Unit

| Test | What it checks |
|---|---|
| Chunking produces multiple chunks for long content | A document over the chunk size threshold splits correctly |
| Chunking respects minimum chunk size | No empty or single-word chunks are produced |
| Chunk indexes are sequential from zero | `ChunkIndex` values are 0, 1, 2... with no gaps |
| Cleaned content strips leading/trailing whitespace | Normalized content has no surrounding whitespace |
| Processing a document with no content marks it as failed | Empty `RawContent` results in `Status = "failed"` with an error message |

#### `ProcessingControllerTests` — Controller

| Test | What it checks |
|---|---|
| `POST /documents/{id}/process` returns `404` for unknown document | Non-existent ID is handled gracefully |
| `POST /documents/{id}/process` transitions status to `processing` then `processed` | Status lifecycle is visible in the response |
| `POST /documents/{id}/process` on an already-processed document re-processes it | Idempotent retry behaviour |
| `GET /documents` returns all ingested documents | List includes correct fields |
| `GET /documents/{id}` returns correct document metadata | Single document lookup works |
| `GET /documents/{id}` returns `404` for unknown ID | Not found is handled gracefully |

---

### Milestone 3: Retrieval

#### `RetrievalServiceTests` — Unit

| Test | What it checks |
|---|---|
| Keyword search returns chunks containing the query term | Basic match works |
| Keyword search returns empty list when no chunks match | No results case is handled |
| Results are ordered by relevance score descending | Top match comes first |
| Retrieval respects a maximum result count | Does not return more chunks than requested |
| Retrieval scoped to a document ID only returns chunks from that document | Per-document filtering works |

#### `QueryControllerTests` — Controller (retrieval layer only, no LLM)

| Test | What it checks |
|---|---|
| `POST /query` returns `400` when question is missing | Validation works |
| `POST /query` returns matching chunks for a known question | Retrieval is wired through the endpoint |
| `POST /query` with unknown `documentId` returns `404` | Scoped query validates the document exists |

---

### Milestone 4: AI Answer Generation

#### `QueryControllerTests` — Controller (with fake LLM)

| Test | What it checks |
|---|---|
| Answer is included in the response | Response shape has an `answer` field |
| Source snippets are included in the response | Response `sources` array is populated |
| No-context case returns a graceful message | When no relevant chunks found, answer says so rather than hallucinating |
| LLM service failure returns `500` with useful error | Downstream failures surface correctly |

#### Manual Tests

These cannot be meaningfully automated without a live LLM:

- Submit a real article URL, ask a question directly answerable from it, confirm the answer is grounded in the source
- Ask a question unrelated to any ingested document, confirm the system does not fabricate an answer
- Ask a question where relevant context is split across multiple chunks, confirm both are cited

---

### Milestone 5: Interface

#### Manual Tests

- Submit a URL via the UI and see it appear in the document list with status `ingested`
- Trigger processing and watch status update to `processed`
- Ask a question via the UI and see an answer with source snippets rendered
- Submit a bad URL via the UI and see a user-facing error (not a raw stack trace)

---

### Milestone 6: Background Worker (if implemented)

#### `BackgroundWorkerTests` — Unit

| Test | What it checks |
|---|---|
| Job is created when document is ingested | A `ProcessingJob` row exists after `POST /ingest` |
| Worker picks up queued job and processes document | Status transitions from `queued` to `processing` to `processed` |
| Failed job increments attempt count | `Attempts` field increments on each failure |
| Failed job stores error message | `ErrorMessage` is populated on failure |
| Retry resets status and re-queues | A failed job can be retried via the retry endpoint |

---

## What Is Not Tested

The following are intentionally excluded:

- **`NormalizeText`** — single line of regex, too trivial to justify a test
- **`FetchUrlAsync` networking** — `HttpClient` call against a real URL; behaviour is the network's, not ours. The important logic (extraction) is covered in `HtmlExtractorTests`
- **EF Core migrations** — framework responsibility, not application logic
- **`GET /health`** — returns a hardcoded value, no logic to protect
- **Auth, multi-user, rate limiting** — out of scope for this prototype
