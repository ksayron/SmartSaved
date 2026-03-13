using Hangfire;
using Microsoft.Extensions.Logging;
using PKB.Application.Interfaces;
using PKB.Application.Services;
using PKB.Domain.Enums;
using PKB.Domain.Interfaces;

namespace PKB.Workers.Jobs;

public class ExtractArticleTextJob : IExtractArticleTextJob
{
    private readonly IKnowledgeItemRepository _itemRepo;
    private readonly IArticleExtractorService _extractor;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ILogger<ExtractArticleTextJob> _logger;

    public ExtractArticleTextJob(
        IKnowledgeItemRepository itemRepo,
        IArticleExtractorService extractor,
        IUnitOfWork unitOfWork,
        ILogger<ExtractArticleTextJob> logger)
    {
        _itemRepo = itemRepo;
        _extractor = extractor;
        _unitOfWork = unitOfWork;
        _logger = logger;
    }

    [AutomaticRetry(Attempts = 3, DelaysInSeconds = new[] { 60, 300, 900 })]
    public async Task ExecuteAsync(Guid itemId, CancellationToken ct)
    {
        var item = await _itemRepo.GetByIdAsync(itemId, ct);
        if (item is null || item.Type != KnowledgeItemType.Link || string.IsNullOrEmpty(item.SourceUrl))
        {
            _logger.LogWarning("Skipping extraction for item {ItemId}: not a link or not found", itemId);
            return;
        }

        _logger.LogInformation("Extracting article text for item {ItemId} from {Url}", itemId, item.SourceUrl);

        var result = await _extractor.ExtractAsync(item.SourceUrl, ct);

        item.SetExtractedText(result.Text, result.ReadingTimeMinutes);
        if (!string.IsNullOrWhiteSpace(result.Title))
            item.UpdateTitle(result.Title);

        await _unitOfWork.SaveChangesAsync(ct);
        _logger.LogInformation("Extracted {WordCount} characters for item {ItemId}", result.Text.Length, itemId);
    }
}
