namespace PKB.Application.DTOs;

public class SearchResultResponse
{
    public Guid Id { get; set; }
    public int ItemNumber { get; set; }
    public string Title { get; set; } = string.Empty;
    public string? SourceUrl { get; set; }
    public string Type { get; set; } = string.Empty;
    public List<string> Tags { get; set; } = new();
    public DateTime CreatedAt { get; set; }
}
