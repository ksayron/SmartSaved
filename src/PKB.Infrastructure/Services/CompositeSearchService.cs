using Microsoft.Extensions.Logging;
using PKB.Application.DTOs;
using PKB.Application.Interfaces;
using PKB.Domain.Entities;

namespace PKB.Infrastructure.Services;

public class CompositeSearchService : ISearchService
{
    private readonly MeilisearchService _meilisearch;
    private readonly FtsSearchService _fts;
    private readonly ILogger<CompositeSearchService> _logger;

    public CompositeSearchService(
        MeilisearchService meilisearch,
        FtsSearchService fts,
        ILogger<CompositeSearchService> logger)
    {
        _meilisearch = meilisearch;
        _fts = fts;
        _logger = logger;
    }

    public async Task IndexItemAsync(KnowledgeItem item, IReadOnlyList<string> tags, CancellationToken ct = default)
    {
        // Index in Meilisearch (FTS doesn't need explicit indexing)
        await _meilisearch.IndexItemAsync(item, tags, ct);
    }

    public async Task<IReadOnlyList<SearchResultResponse>> SearchAsync(Guid userId, string query, CancellationToken ct = default)
    {
        // Try Meilisearch first
        var results = await _meilisearch.SearchAsync(userId, query, ct);
        if (results.Count > 0)
            return results;

        // Fallback to PostgreSQL FTS
        _logger.LogInformation("Meilisearch returned 0 results, falling back to PostgreSQL FTS for query '{Query}'", query);
        return await _fts.SearchAsync(userId, query, ct);
    }
}
