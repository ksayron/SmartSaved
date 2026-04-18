using PKB.Domain.Enums;

namespace PKB.Application.DTOs;

public class ItemResponse
{
    public Guid Id { get; set; }
    public int ItemNumber { get; set; }
    public KnowledgeItemType Type { get; set; }
    public string Title { get; set; } = string.Empty;
    public string? Content { get; set; }
    public string? SourceUrl { get; set; }
    public string? Summary { get; set; }
    public int? ReadingTimeMinutes { get; set; }
    public ReadingStatus Status { get; set; }
    public ProcessingStatus ProcessingStatus { get; set; }
    public bool IsImportant { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? DeletedAt { get; set; }
    public List<string> Tags { get; set; } = new();
}
