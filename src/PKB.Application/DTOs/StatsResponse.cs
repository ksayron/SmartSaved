namespace PKB.Application.DTOs;

public class StatsResponse
{
    public int TotalItems { get; set; }
    public int LinkCount { get; set; }
    public int NoteCount { get; set; }
    public int PdfCount { get; set; }
    public int UnreadCount { get; set; }
    public int ImportantCount { get; set; }
}
