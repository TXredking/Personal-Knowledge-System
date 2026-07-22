# Personal Knowledge System — Build Plan

## Recommended Build Order

### Milestone 0: Project Scaffolding ✅

Already completed.

- [x] Initialize repo
- [x] Add initial Next.js frontend (TypeScript)
- [x] Add initial .NET 10 API project
- [x] Set up Docker Compose with Postgres
- [x] Connect API to DB (EF Core)
- [x] Connect frontend to backend
- [x] Add `/health` endpoint
- [x] Configure CORS policy for client-side fetching

### Milestone 1: Ingest And Store ✅

Completed. The API accepts URL and pasted-text ingestion requests, validates input, extracts or normalizes content, stores a `Document` row, and returns a real document ID.

- [x] Create `POST /ingest`
- [x] Validate URL/text requests
- [x] Fetch URL HTML
- [x] Extract readable text
- [x] Normalize pasted text
- [x] Store document metadata and raw content

### Milestone 2: Process Documents

- [ ] Add document statuses
- [ ] Add chunk model/table
- [ ] Add processing service
- [ ] Store chunks
- [ ] Add document listing/status endpoints

### Milestone 3: Retrieve Context

- [ ] Add retrieval service
- [ ] Start with keyword search if needed
- [ ] Add embeddings when ready
- [ ] Return top chunks for a question

### Milestone 4: Generate Answers

- [ ] Add query endpoint
- [ ] Add LLM service
- [ ] Prompt with retrieved chunks
- [ ] Return answer plus sources

### Milestone 5: Usability And Infra

- [ ] Add simple UI or polish Swagger flow
- [ ] Add background processing if not already added
- [ ] Add retry/failure handling
- [x] Add basic tests

---

## Phase 1: Ingestion ✅

Phase 1 is complete in the current codebase. The detailed notes below are retained as implementation reference.

### Goal

For this phase, the goal is not perfect extraction. It is:

Accept input, turn it into usable text, save it, and have a clean path into later processing.

Keep it narrow.

Break the ingestion work into four small chunks:

1. Accept input
2. Validate and normalize it
3. Fetch/extract content
4. Save raw document record

### Target End State

- User can submit either:
  - a URL
  - pasted text
- Backend accepts it
- Backend extracts a normalized text payload
- Backend stores:
  - source type
  - source URL if applicable
  - title if available
  - raw text/content
  - status

### 1. Create `POST /ingest` Endpoint Stub ✅

**Trello Card:** Create `POST /ingest` endpoint stub
Done = endpoint accepts JSON and returns placeholder success response.

#### Request Shape

```json
{
  "type": "url",
  "url": "https://example.com/article"
}
```

or

```json
{
  "type": "text",
  "text": "Some pasted text here"
}
```

#### Suggested DTOs

```csharp
public class IngestRequest
{
    public string Type { get; set; } = ""; // "url" or "text"
    public string? Url { get; set; }
    public string? Text { get; set; }
}

public class IngestResponse
{
    public int DocumentId { get; set; }
    public string Status { get; set; } = "";
    public string Message { get; set; } = "";
}
```

#### Minimal Endpoint

```csharp
app.MapPost("/ingest", (IngestRequest request) =>
{
    return Results.Ok(new IngestResponse
    {
        DocumentId = 0,
        Status = "received",
        Message = $"Received ingest request of type '{request.Type}'"
    });
});
```

#### Done When

- Endpoint compiles
- You can hit it from Swagger, Postman, or curl
- It returns JSON

---

### 2. Add URL/Text Input Validation ✅

**Trello Card:** Validate ingest request input
Done = invalid URL/text requests return `400` with useful message.

#### Rules

- `type` must be `"url"` or `"text"`
- If `type == "url"`:
  - `url` must be present
  - it must parse as an absolute URL
- If `type == "text"`:
  - `text` must be present
  - trimmed text must not be empty

#### Validation Helper

```csharp
static string? ValidateIngestRequest(IngestRequest request)
{
    if (string.IsNullOrWhiteSpace(request.Type))
        return "Type is required.";

    var type = request.Type.Trim().ToLowerInvariant();

    if (type != "url" && type != "text")
        return "Type must be 'url' or 'text'.";

    if (type == "url")
    {
        if (string.IsNullOrWhiteSpace(request.Url))
            return "Url is required when type is 'url'.";

        if (!Uri.TryCreate(request.Url, UriKind.Absolute, out _))
            return "Url must be a valid absolute URL.";
    }

    if (type == "text")
    {
        if (string.IsNullOrWhiteSpace(request.Text))
            return "Text is required when type is 'text'.";
    }

    return null;
}
```

#### Updated Endpoint

```csharp
app.MapPost("/ingest", (IngestRequest request) =>
{
    var error = ValidateIngestRequest(request);
    if (error is not null)
        return Results.BadRequest(new { error });

    return Results.Ok(new IngestResponse
    {
        DocumentId = 0,
        Status = "received",
        Message = "Valid ingest request received."
    });
});
```

#### Done When

- Bad payload gets `400`
- Good payload gets `200`

---

### 3. Add URL Fetch Handling ✅

**Trello Card:** Fetch HTML from submitted URL
Done = backend can retrieve raw HTML from a valid URL.

Use `HttpClient`. Do not worry yet about anti-bot sites, JS-rendered pages, perfect parsing, or retries.

#### Register `HttpClient`

```csharp
builder.Services.AddHttpClient();
```

#### Fetch Helper

```csharp
static async Task<string> FetchHtmlAsync(string url, HttpClient httpClient)
{
    using var response = await httpClient.GetAsync(url);
    response.EnsureSuccessStatusCode();
    return await response.Content.ReadAsStringAsync();
}
```

#### Endpoint Version

```csharp
app.MapPost("/ingest", async (IngestRequest request, IHttpClientFactory httpClientFactory) =>
{
    var error = ValidateIngestRequest(request);
    if (error is not null)
        return Results.BadRequest(new { error });

    if (request.Type.Trim().ToLowerInvariant() == "url")
    {
        try
        {
            var client = httpClientFactory.CreateClient();
            var html = await FetchHtmlAsync(request.Url!, client);

            return Results.Ok(new
            {
                status = "fetched",
                htmlLength = html.Length
            });
        }
        catch (Exception ex)
        {
            return Results.BadRequest(new
            {
                error = "Failed to fetch URL.",
                detail = ex.Message
            });
        }
    }

    return Results.Ok(new
    {
        status = "received-text",
        textLength = request.Text!.Length
    });
});
```

#### Done When

- Valid URL returns fetched status
- Bad URL or fetch failure returns useful error

---

### 4. Extract Text From HTML ✅

**Trello Card:** Extract readable text from HTML response
Done = HTML becomes cleaned text string.

For version 1: strip scripts/styles, remove tags, decode HTML entities, normalize whitespace.

#### Install HtmlAgilityPack

```shell
dotnet add package HtmlAgilityPack
```

#### Helper

```csharp
using HtmlAgilityPack;
using System.Net;
using System.Text.RegularExpressions;

static string ExtractTextFromHtml(string html)
{
    var doc = new HtmlDocument();
    doc.LoadHtml(html);

    var scripts = doc.DocumentNode.SelectNodes("//script|//style");
    if (scripts != null)
    {
        foreach (var node in scripts)
            node.Remove();
    }

    var text = doc.DocumentNode.InnerText;
    text = WebUtility.HtmlDecode(text);
    text = Regex.Replace(text, @"\s+", " ").Trim();

    return text;
}
```

#### Optional Title Extraction

```csharp
static string? ExtractTitleFromHtml(string html)
{
    var doc = new HtmlDocument();
    doc.LoadHtml(html);

    return doc.DocumentNode.SelectSingleNode("//title")?.InnerText?.Trim();
}
```

#### Endpoint Change

After fetching HTML:

```csharp
var text = ExtractTextFromHtml(html);
var title = ExtractTitleFromHtml(html);
```

Return:

```csharp
return Results.Ok(new
{
    status = "extracted",
    title,
    textPreview = text.Length > 300 ? text[..300] : text,
    textLength = text.Length
});
```

#### Done When

- URL becomes cleaned text
- Title is captured when available

---

### 5. Add Text Input Option ✅

**Trello Card:** Handle pasted text ingestion path
Done = pasted text is normalized and returns same output shape as URL flow.

#### Normalize Helper

```csharp
static string NormalizeText(string text)
{
    return Regex.Replace(text, @"\s+", " ").Trim();
}
```

#### Logic

```csharp
if (request.Type.Trim().ToLowerInvariant() == "text")
{
    var normalizedText = NormalizeText(request.Text!);

    return Results.Ok(new
    {
        status = "extracted",
        title = "Pasted Text",
        textPreview = normalizedText.Length > 300 ? normalizedText[..300] : normalizedText,
        textLength = normalizedText.Length
    });
}
```

#### Done When

- Text path behaves similarly to URL path
- Both flows produce normalized content

---

### 6. Save Raw Content To DB ✅

**Trello Card:** Save ingested document record to database
Done = ingest creates a document row with source metadata and raw content.

#### Add `DbSet`

```csharp
public DbSet<Document> Documents { get; set; }
```

#### Migration

```shell
dotnet ef migrations add AddDocumentFields
dotnet ef database update
```

#### Save Logic

```csharp
app.MapPost("/ingest", async (
    IngestRequest request,
    IHttpClientFactory httpClientFactory,
    AppDbContext db) =>
{
    var error = ValidateIngestRequest(request);
    if (error is not null)
        return Results.BadRequest(new { error });

    string? title = null;
    string rawContent = "";
    string? sourceUrl = null;
    var sourceType = request.Type.Trim().ToLowerInvariant();

    if (sourceType == "url")
    {
        try
        {
            sourceUrl = request.Url!;
            var client = httpClientFactory.CreateClient();
            var html = await FetchHtmlAsync(sourceUrl, client);
            rawContent = ExtractTextFromHtml(html);
            title = ExtractTitleFromHtml(html);
        }
        catch (Exception ex)
        {
            return Results.BadRequest(new
            {
                error = "Failed to fetch or extract content from URL.",
                detail = ex.Message
            });
        }
    }
    else
    {
        rawContent = NormalizeText(request.Text!);
        title = "Pasted Text";
    }

    var document = new Document
    {
        SourceType = sourceType,
        SourceUrl = sourceUrl,
        Title = title,
        RawContent = rawContent,
        Status = "ingested"
    };

    db.Documents.Add(document);
    await db.SaveChangesAsync();

    return Results.Ok(new IngestResponse
    {
        DocumentId = document.Id,
        Status = document.Status,
        Message = "Document ingested successfully."
    });
});
```

#### Done When

- A row appears in DB
- Response contains real `DocumentId`

---

## Phase 2: Processing

### Goal

Turn stored raw content into searchable chunks.

### Work Items

- Add a processing service.
- Normalize raw content into cleaned content.
- Split cleaned content into chunks.
- Store chunks in `DocumentChunks`.
- Update document status from `ingested` to `processing` to `processed`.
- Save errors and mark documents as `failed` when processing fails.

### Chunking Rules

- Split by paragraphs first.
- Combine paragraphs until a target size is reached.
- Use a rough character count instead of precise token counting.
- Preserve chunk order with `ChunkIndex`.

Suggested first target: 1,000 to 1,500 characters per chunk. Skip overlap initially.

### Done When

- An ingested document can be processed into multiple chunks.
- Chunks are stored with document IDs and chunk indexes.
- Failed processing updates status and error fields.

---

## Phase 3: Embeddings And Retrieval

### Goal

Make chunks searchable by semantic similarity.

### Work Items

- Add an embedding service abstraction.
- Generate embeddings for each chunk.
- Store embeddings or embedding references.
- Add a retrieval service.
- Embed the user's question.
- Return top matching chunks.

### Prototype Shortcut

If embeddings slow down progress, implement keyword search first and keep the retrieval service interface shaped so embeddings can replace it later.

Acceptable order:

1. keyword search
2. embedding-backed search
3. better ranking and filtering

### Done When

- A question can retrieve relevant chunks from stored documents.
- Retrieval returns chunk IDs, document IDs, snippets, and scores when available.

---

## Phase 4: AI Answer Generation

### Goal

Use retrieved chunks as context for an LLM-generated answer.

### Work Items

- Add an LLM service abstraction.
- Build a prompt that includes:
  - user question
  - retrieved chunks
  - instruction to answer only from provided context
- Return an answer with source snippets.
- Handle the no-context case gracefully.

### Answer Behavior

The system should:

- answer from retrieved content
- avoid pretending it knows something when context is missing
- include sources when possible
- keep the response concise

### Done When

- `POST /query` accepts a question.
- The system retrieves relevant chunks.
- The system sends the chunks to an LLM.
- The response includes an answer and sources.

---

## Phase 5: Interface

### Goal

Provide a minimal usable workflow.

### Acceptable First Version

Swagger is acceptable for proving the backend flow.

Minimum endpoints:

- `POST /ingest`
- `GET /documents`
- `GET /documents/{id}`
- `POST /query`

### Better Version

Add a small web UI with:

- URL submission
- document list
- document status display
- question input
- answer display
- source snippets

### Done When

- A user can complete the minimal feature set without manually inspecting the database.

---

## Phase 6: Optional Infra

### Recommended Option: Background Worker

Move processing out of the ingestion request.

Flow:

1. `POST /ingest` creates document record.
2. System queues a processing job.
3. Worker picks up job.
4. Worker extracts, chunks, and embeds content.
5. Document status updates as work progresses.

### Why This Is Worth Adding

- It shows pipeline design.
- It avoids long-running HTTP requests.
- It creates a useful failure/retry story.
- It looks like a real production-minded decision without becoming too large.

### Done When

- Ingestion returns quickly.
- Processing happens separately.
- Job failures are visible.
- A failed job can be retried.

---

## Good Enough Test Cases

### Ingestion Success

- Submit a normal article or simple site URL.
- Submit a pasted paragraph.

### Ingestion Failure

- Submit a malformed URL.
- Submit a nonexistent domain.
- Submit empty text.
- Submit whitespace-only text.

### Processing Success

- Process a document with several paragraphs.
- Confirm multiple chunks are created in order.

### Processing Failure

- Process a document with no usable content.
- Confirm status becomes `failed` and an error message is stored.

### Query Success

- Ask a question whose answer exists in an ingested document.
- Confirm relevant chunks are retrieved.
- Confirm the answer references the stored content.

### Query Failure

- Ask a question unrelated to stored content.
- Confirm the system says it does not have enough context.

---

## Suggested Trello Cards

### Ingestion

- Create `IngestRequest` DTO
- Add `/ingest` POST route
- Add ingest request validation
- Register `HttpClient`
- Implement URL fetch helper
- Install HtmlAgilityPack
- Implement HTML-to-text extraction
- Implement title extraction
- Add pasted-text normalization path
- Expand `Document` model for ingestion metadata
- Add migration for document fields
- Save ingested document to DB
- Test ingest endpoint with URL input
- Test ingest endpoint with text input
- Test invalid ingest inputs

### Processing

- Add `DocumentChunk` model
- Add document status fields
- Add processing service
- Implement text cleanup
- Implement chunking
- Save chunks to DB
- Add processing failure handling
- Add process/retry endpoint or queue processing after ingestion

### Retrieval And AI

- Add query request/response DTOs
- Add retrieval service
- Implement keyword retrieval baseline
- Add embedding service
- Generate embeddings for chunks
- Retrieve top chunks by question
- Add LLM answer service
- Return answer with source snippets

### Interface And Infra

- Add document list endpoint
- Add document detail endpoint
- Add minimal UI or Swagger workflow
- Add background worker
- Add processing job model if needed
- Add retry failed job behavior
- Add end-to-end happy path test
