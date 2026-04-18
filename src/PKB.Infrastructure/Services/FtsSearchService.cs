using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using PKB.Application.DTOs;
using PKB.Application.Interfaces;
using PKB.Domain.Entities;
using PKB.Infrastructure.Data;

namespace PKB.Infrastructure.Services;

public class FtsSearchService : ISearchService
{
    private readonly PkbDbContext _db;
    private readonly ILogger<FtsSearchService> _logger;

    public FtsSearchService(PkbDbContext db, ILogger<FtsSearchService> logger)
    {
        _db = db;
        _logger = logger;
    }

    public Task IndexItemAsync(KnowledgeItem item, IReadOnlyList<string> tags, CancellationToken ct = default)
    {
        // No-op for FTS: PostgreSQL queries live data directly
        return Task.CompletedTask;
    }

    public async Task<IReadOnlyList<SearchResultResponse>> SearchAsync(Guid userId, string query, CancellationToken ct = default)
    {
        try
        {
            // Build tsquery from user input — plainto_tsquery handles Russian and English
            var results = await _db.KnowledgeItems
                .Include(k => k.ItemTags).ThenInclude(it => it.Tag)
                .Where(k => k.UserId == userId && k.DeletedAt == null)
                .Where(k =>
                    EF.Functions.ToTsVector("russian", k.Title + " " + (k.Content ?? "") + " " + (k.ExtractedText ?? ""))
                        .Matches(EF.Functions.PlainToTsQuery("russian", query))
                    ||
                    EF.Functions.ToTsVector("english", k.Title + " " + (k.Content ?? "") + " " + (k.ExtractedText ?? ""))
                        .Matches(EF.Functions.PlainToTsQuery("english", query))
                    ||
                    EF.Functions.ILike(k.Title, $"%{query}%")
                )
                .OrderByDescending(k => k.CreatedAt)
                .Take(20)
                .Select(k => new SearchResultResponse
                {
                    Id = k.Id,
                    ItemNumber = k.ItemNumber,
                    Title = k.Title,
                    SourceUrl = k.SourceUrl,
                    Type = k.Type.ToString(),
                    Tags = k.ItemTags.Select(it => it.Tag.Name).ToList(),
                    CreatedAt = k.CreatedAt
                })
                .ToListAsync(ct);

            _logger.LogInformation("FTS search for '{Query}' returned {Count} results", query, results.Count);
            return results;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "FTS search failed for user {UserId}, query '{Query}'", userId, query);
            return Array.Empty<SearchResultResponse>();
        }
    }
}
