using Meilisearch;
using Microsoft.Extensions.Logging;
using PKB.Application.DTOs;
using PKB.Application.Interfaces;
using PKB.Domain.Entities;

namespace PKB.Infrastructure.Services;

public class MeilisearchService : ISearchService
{
    private const string IndexName = "knowledge_items";
    private readonly MeilisearchClient _client;
    private readonly ILogger<MeilisearchService> _logger;

    public MeilisearchService(MeilisearchClient client, ILogger<MeilisearchService> logger)
    {
        _client = client;
        _logger = logger;
    }

    public async Task IndexItemAsync(KnowledgeItem item, IReadOnlyList<string> tags, CancellationToken ct = default)
    {
        try
        {
            var index = _client.Index(IndexName);
            var doc = new SearchDocument
            {
                Id = item.Id.ToString(),
                UserId = item.UserId.ToString(),
                ItemNumber = item.ItemNumber,
                Title = item.Title,
                Content = item.Content ?? string.Empty,
                ExtractedText = item.ExtractedText ?? string.Empty,
                SourceUrl = item.SourceUrl ?? string.Empty,
                Type = item.Type.ToString(),
                Status = item.Status.ToString(),
                Tags = tags.ToList(),
                CreatedAt = item.CreatedAt
            };

            await index.AddDocumentsAsync(new[] { doc }, primaryKey: "id", cancellationToken: ct);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to index item {ItemId} in Meilisearch", item.Id);
        }
    }

    public async Task<IReadOnlyList<SearchResultResponse>> SearchAsync(Guid userId, string query, CancellationToken ct = default)
    {
        try
        {
            var index = _client.Index(IndexName);
            var results = await index.SearchAsync<SearchDocument>(query,
                new SearchQuery { Filter = $"userId = \"{userId}\"" },
                ct);

            return results.Hits.Select(hit => new SearchResultResponse
            {
                Id = Guid.Parse(hit.Id),
                ItemNumber = hit.ItemNumber,
                Title = hit.Title,
                SourceUrl = string.IsNullOrEmpty(hit.SourceUrl) ? null : hit.SourceUrl,
                Type = hit.Type,
                Tags = hit.Tags,
                CreatedAt = hit.CreatedAt
            }).ToList();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Meilisearch query failed for user {UserId}", userId);
            return Array.Empty<SearchResultResponse>();
        }
    }

    public async Task ConfigureIndexAsync(CancellationToken ct = default)
    {
        try
        {
            await _client.CreateIndexAsync(IndexName, "id");
            var index = _client.Index(IndexName);
            await index.UpdateFilterableAttributesAsync(new[] { "userId", "type", "status", "tags" });
            await index.UpdateSearchableAttributesAsync(new[] { "title", "tags", "extractedText", "content" });
            await index.UpdateSortableAttributesAsync(new[] { "createdAt" });
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to configure Meilisearch index. It may already be configured.");
        }
    }
}

internal class SearchDocument
{
    public string Id { get; set; } = string.Empty;
    public string UserId { get; set; } = string.Empty;
    public int ItemNumber { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Content { get; set; } = string.Empty;
    public string ExtractedText { get; set; } = string.Empty;
    public string SourceUrl { get; set; } = string.Empty;
    public string Type { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public List<string> Tags { get; set; } = new();
    public DateTime CreatedAt { get; set; }
}
