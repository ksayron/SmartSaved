using Hangfire;
using Microsoft.Extensions.Logging;
using PKB.Application.Interfaces;
using PKB.Application.Services;
using PKB.Domain.Entities;
using PKB.Domain.Interfaces;

namespace PKB.Workers.Jobs;

public class GenerateTagsJob : IGenerateTagsJob
{
    private readonly IKnowledgeItemRepository _itemRepo;
    private readonly ITagRepository _tagRepo;
    private readonly ITagGeneratorService _tagGenerator;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IBackgroundJobClient _backgroundJobs;
    private readonly ILogger<GenerateTagsJob> _logger;

    public GenerateTagsJob(
        IKnowledgeItemRepository itemRepo,
        ITagRepository tagRepo,
        ITagGeneratorService tagGenerator,
        IUnitOfWork unitOfWork,
        IBackgroundJobClient backgroundJobs,
        ILogger<GenerateTagsJob> logger)
    {
        _itemRepo = itemRepo;
        _tagRepo = tagRepo;
        _tagGenerator = tagGenerator;
        _unitOfWork = unitOfWork;
        _backgroundJobs = backgroundJobs;
        _logger = logger;
    }

    [AutomaticRetry(Attempts = 2)]
    public async Task ExecuteAsync(Guid itemId, CancellationToken ct)
    {
        var item = await _itemRepo.GetByIdAsync(itemId, ct);
        if (item is null)
        {
            _logger.LogWarning("Item {ItemId} not found for tag generation", itemId);
            return;
        }

        var textForTagging = item.ExtractedText ?? item.Content ?? item.Title;
        var tagNames = _tagGenerator.GenerateTags(textForTagging);

        _logger.LogInformation("Generated {Count} tags for item {ItemId}: {Tags}",
            tagNames.Count, itemId, string.Join(", ", tagNames));

        foreach (var tagName in tagNames)
        {
            var tag = await _tagRepo.GetByNameAsync(tagName, ct);
            if (tag is null)
            {
                tag = new Tag(tagName);
                await _tagRepo.AddAsync(tag, ct);
            }

            var existingTags = await _tagRepo.GetTagsByItemIdAsync(itemId, ct);
            if (existingTags.All(t => t.Name != tag.Name))
            {
                await _tagRepo.AddItemTagAsync(new ItemTag(itemId, tag.Id), ct);
            }
        }

        await _unitOfWork.SaveChangesAsync(ct);

        // Re-index item with tags
        _backgroundJobs.Enqueue<IIndexItemForSearchJob>(
            j => j.ExecuteAsync(itemId, CancellationToken.None));
    }
}
