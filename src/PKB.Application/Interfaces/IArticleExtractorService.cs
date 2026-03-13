namespace PKB.Application.Interfaces;

public interface IArticleExtractorService
{
    Task<ArticleExtractionResult> ExtractAsync(string url, CancellationToken ct = default);
}

public class ArticleExtractionResult
{
    public string Title { get; set; } = string.Empty;
    public string Text { get; set; } = string.Empty;
    public int ReadingTimeMinutes { get; set; }
}
