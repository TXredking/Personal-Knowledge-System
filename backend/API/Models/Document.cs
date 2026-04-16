namespace API.Models;

public class Document
{
    public int Id { get; set; }
    public string SourceType { get; set; } = ""; // "url" or "text"
    public string? SourceUrl { get; set; }
    public string? Title { get; set; }
    public string RawContent { get; set; } = "";
    public string Status { get; set; } = "ingested";
    public string? ErrorMessage { get; set; }
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}
