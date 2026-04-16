namespace API.DTOs;

public class IngestResponse
{
    public int DocumentId { get; set; }
    public string Status { get; set; } = "";
    public string Message { get; set; } = "";
}
