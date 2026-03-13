namespace PKB.Application.DTOs;

public class DigestResponse
{
    public int TotalItems { get; set; }
    public int ArticleCount { get; set; }
    public int NoteCount { get; set; }
    public int PdfCount { get; set; }
    public int UnreadCount { get; set; }
    public int EstimatedReadingTimeMinutes { get; set; }
    public List<TagCount> TopTags { get; set; } = new();
    public DateTime PeriodStart { get; set; }
    public DateTime PeriodEnd { get; set; }
}

public class TagCount
{
    public string Name { get; set; } = string.Empty;
    public int Count { get; set; }
}
