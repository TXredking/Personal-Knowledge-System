using API.Data;
using API.DTOs;
using API.Models;
using API.Services;
using Microsoft.AspNetCore.Mvc;

namespace API.Controllers;

[ApiController]
[Route("[controller]")]
public class IngestController(AppDbContext db, IngestionService ingestion) : ControllerBase
{
    [HttpPost]
    public async Task<IActionResult> Post([FromBody] IngestRequest request)
    {
        // Keep validation at the API boundary so bad input never reaches storage.
        var error = Validate(request);
        if (error is not null)
            return BadRequest(new { error });

        var type = request.Type.Trim().ToLowerInvariant();
        string rawContent;
        string? title;
        string? sourceUrl = null;

        if (type == "url")
        {
            try
            {
                sourceUrl = request.Url!;
                // URL ingestion converts a web page into the raw text this system will process later.
                (rawContent, title) = await ingestion.FetchUrlAsync(sourceUrl);
            }
            catch (Exception ex)
            {
                return BadRequest(new { error = "Failed to fetch URL.", detail = ex.Message });
            }
        }
        else
        {
            // Pasted text is already user-provided content, so it only needs basic cleanup for now.
            rawContent = ingestion.NormalizeText(request.Text!);
            title = "Pasted Text";
        }

        // At this stage "ingested" means the source was accepted, normalized, and saved.
        // Later processing will split this raw content into searchable chunks.
        var document = new Document
        {
            SourceType = type,
            SourceUrl = sourceUrl,
            Title = title,
            RawContent = rawContent,
            Status = "ingested"
        };

        db.Documents.Add(document);
        await db.SaveChangesAsync();

        return Ok(new IngestResponse
        {
            DocumentId = document.Id,
            Status = document.Status,
            Message = "Document ingested successfully."
        });
    }

    private static string? Validate(IngestRequest request)
    {
        // The first prototype intentionally supports only URL and pasted text inputs.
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

        if (type == "text" && string.IsNullOrWhiteSpace(request.Text))
            return "Text is required when type is 'text'.";

        return null;
    }
}
