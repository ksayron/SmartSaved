using Hangfire;
using MediatR;
using Microsoft.Extensions.Logging;
using PKB.Application.Events;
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
    private readonly IMediator _mediator;
    private readonly ILogger<ExtractArticleTextJob> _logger;

    public ExtractArticleTextJob(
        IKnowledgeItemRepository itemRepo,
        IArticleExtractorService extractor,
        IUnitOfWork unitOfWork,
        IMediator mediator,
        ILogger<ExtractArticleTextJob> logger)
    {
        _itemRepo = itemRepo;
        _extractor = extractor;
        _unitOfWork = unitOfWork;
        _mediator = mediator;
        _logger = logger;
    }

    [AutomaticRetry(Attempts = 3, DelaysInSeconds = new[] { 60, 300, 900 })]
    public async Task ExecuteAsync(Guid itemId, CancellationToken ct)
    {
        var item = await _itemRepo.GetByIdAsync(itemId, ct);
        if (item is null)
        {
            _logger.LogWarning("Item {ItemId} not found for extraction", itemId);
            return;
        }

        if (item.Type != KnowledgeItemType.Link || string.IsNullOrEmpty(item.SourceUrl))
        {
            _logger.LogInformation("Skipping extraction for item {ItemId} (type={Type})", itemId, item.Type);
            return;
        }

        item.SetProcessingStatus(ProcessingStatus.Extracting);
        await _unitOfWork.SaveChangesAsync(ct);

        _logger.LogInformation("Extracting article from {Url} for item {ItemId}", item.SourceUrl, itemId);

        var result = await _extractor.ExtractAsync(item.SourceUrl, ct);

        item.SetExtractedText(result.Text, result.ReadingTimeMinutes);
        if (!string.IsNullOrWhiteSpace(result.Title))
            item.UpdateTitle(result.Title);

        await _unitOfWork.SaveChangesAsync(ct);
        _logger.LogInformation("Extracted {CharCount} chars for item {ItemId}", result.Text.Length, itemId);

        // Always publish so tags/summary pipeline continues (use title as fallback if no text)
        var textForPipeline = !string.IsNullOrWhiteSpace(result.Text) ? result.Text : item.Title;
        await _mediator.Publish(new TextExtractedEvent(itemId, textForPipeline), ct);
    }
}
