using AngleSharp;
using AngleSharp.Dom;
using Microsoft.Extensions.Logging;
using PKB.Application.Interfaces;

namespace PKB.Infrastructure.Services;

public class AngleSharpArticleExtractor : IArticleExtractorService
{
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly ILogger<AngleSharpArticleExtractor> _logger;

    public AngleSharpArticleExtractor(IHttpClientFactory httpClientFactory, ILogger<AngleSharpArticleExtractor> logger)
    {
        _httpClientFactory = httpClientFactory;
        _logger = logger;
    }

    public async Task<ArticleExtractionResult> ExtractAsync(string url, CancellationToken ct = default)
    {
        var client = _httpClientFactory.CreateClient("ArticleExtractor");
        string html;
        try
        {
            html = await client.GetStringAsync(url, ct);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to fetch URL: {Url}", url);
            return new ArticleExtractionResult { Title = url, Text = string.Empty, ReadingTimeMinutes = 0 };
        }

        var config = Configuration.Default;
        var context = BrowsingContext.New(config);
        var document = await context.OpenAsync(req => req.Content(html), ct);

        var title = ExtractTitle(document);
        var text = ExtractText(document);
        var wordCount = text.Split(Array.Empty<char>(), StringSplitOptions.RemoveEmptyEntries).Length;
        var readingTime = Math.Max(1, wordCount / 200);

        return new ArticleExtractionResult
        {
            Title = string.IsNullOrWhiteSpace(title) ? url : title,
            Text = text,
            ReadingTimeMinutes = readingTime
        };
    }

    private static string ExtractTitle(IDocument document)
    {
        // Try og:title first, then <title>, then first <h1>
        var ogTitle = document.QuerySelector("meta[property='og:title']")?.GetAttribute("content");
        if (!string.IsNullOrWhiteSpace(ogTitle)) return ogTitle;

        var titleElement = document.QuerySelector("title");
        if (!string.IsNullOrWhiteSpace(titleElement?.TextContent)) return titleElement!.TextContent.Trim();

        var h1 = document.QuerySelector("h1");
        if (!string.IsNullOrWhiteSpace(h1?.TextContent)) return h1!.TextContent.Trim();

        return string.Empty;
    }

    private static string ExtractText(IDocument document)
    {
        // Remove non-content elements
        foreach (var selector in new[] { "script", "style", "nav", "footer", "header", "aside", "noscript", "iframe" })
        {
            foreach (var element in document.QuerySelectorAll(selector).ToList())
            {
                element.Remove();
            }
        }

        // Try to find main content area
        var content = document.QuerySelector("article")
            ?? document.QuerySelector("main")
            ?? document.QuerySelector("[role='main']")
            ?? document.Body;

        if (content is null) return string.Empty;

        var text = content.TextContent;
        // Collapse whitespace
        text = System.Text.RegularExpressions.Regex.Replace(text, @"\s+", " ").Trim();
        return text;
    }
}
