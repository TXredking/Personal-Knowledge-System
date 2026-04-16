namespace API.DTOs;

public class IngestRequest
{
    public string Type { get; set; } = ""; // "url" or "text"
    public string? Url { get; set; }
    public string? Text { get; set; }
}
