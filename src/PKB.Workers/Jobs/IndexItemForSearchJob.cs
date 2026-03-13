using Hangfire;
using Microsoft.Extensions.Logging;
using PKB.Application.Interfaces;
using PKB.Application.Services;
using PKB.Domain.Interfaces;

namespace PKB.Workers.Jobs;

public class IndexItemForSearchJob : IIndexItemForSearchJob
{
    private readonly IKnowledgeItemRepository _itemRepo;
    private readonly ITagRepository _tagRepo;
    private readonly ISearchService _searchService;
    private readonly ILogger<IndexItemForSearchJob> _logger;

    public IndexItemForSearchJob(
        IKnowledgeItemRepository itemRepo,
        ITagRepository tagRepo,
        ISearchService searchService,
        ILogger<IndexItemForSearchJob> logger)
    {
        _itemRepo = itemRepo;
        _tagRepo = tagRepo;
        _searchService = searchService;
        _logger = logger;
    }

    [AutomaticRetry(Attempts = 3, DelaysInSeconds = new[] { 30, 60, 120 })]
    public async Task ExecuteAsync(Guid itemId, CancellationToken ct)
    {
        var item = await _itemRepo.GetByIdAsync(itemId, ct);
        if (item is null)
        {
            _logger.LogWarning("Item {ItemId} not found for search indexing", itemId);
            return;
        }

        var tags = await _tagRepo.GetTagsByItemIdAsync(itemId, ct);
        var tagNames = tags.Select(t => t.Name).ToList();

        await _searchService.IndexItemAsync(item, tagNames, ct);
        _logger.LogInformation("Indexed item {ItemId} for search with {TagCount} tags", itemId, tagNames.Count);
    }
}
