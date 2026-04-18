using Hangfire;
using MediatR;
using Microsoft.Extensions.Logging;
using PKB.Application.Events;
using PKB.Application.Interfaces;
using PKB.Domain.Enums;
using PKB.Domain.Interfaces;

namespace PKB.Workers.Jobs;

public interface IGenerateSummaryJob
{
    Task ExecuteAsync(Guid itemId, CancellationToken ct);
}

public class GenerateSummaryJob : IGenerateSummaryJob
{
    private readonly IKnowledgeItemRepository _itemRepo;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IAiTextGenerator _aiGenerator;
    private readonly IMediator _mediator;
    private readonly ILogger<GenerateSummaryJob> _logger;

    private const string SystemPrompt =
        "Ты — ассистент для создания кратких описаний сохранённых материалов. " +
        "Напиши краткое описание (2-3 предложения) следующего текста на русском языке. " +
        "Передай основную суть и ключевые темы. Только описание, без вступления.";

    public GenerateSummaryJob(
        IKnowledgeItemRepository itemRepo,
        IUnitOfWork unitOfWork,
        IAiTextGenerator aiGenerator,
        IMediator mediator,
        ILogger<GenerateSummaryJob> logger)
    {
        _itemRepo = itemRepo;
        _unitOfWork = unitOfWork;
        _aiGenerator = aiGenerator;
        _mediator = mediator;
        _logger = logger;
    }

    [AutomaticRetry(Attempts = 2, DelaysInSeconds = new[] { 30, 120 })]
    public async Task ExecuteAsync(Guid itemId, CancellationToken ct)
    {
        var item = await _itemRepo.GetByIdAsync(itemId, ct);
        if (item is null)
        {
            _logger.LogWarning("Item {ItemId} not found for summary generation", itemId);
            return;
        }

        var text = item.ExtractedText ?? item.Content;
        if (string.IsNullOrWhiteSpace(text))
        {
            _logger.LogInformation("No text to summarize for item {ItemId}, marking done", itemId);
            item.SetProcessingStatus(ProcessingStatus.Done);
            await _unitOfWork.SaveChangesAsync(ct);
            return;
        }

        item.SetProcessingStatus(ProcessingStatus.Summarizing);
        await _unitOfWork.SaveChangesAsync(ct);

        // Truncate long text for the AI (keep first ~4000 chars)
        var inputText = text.Length > 4000 ? text[..4000] : text;

        try
        {
            var summary = await _aiGenerator.GenerateAsync(SystemPrompt, inputText, AiModelTier.Cheap, ct);

            if (!string.IsNullOrWhiteSpace(summary))
            {
                item.SetSummary(summary);
                await _unitOfWork.SaveChangesAsync(ct);
                _logger.LogInformation("Generated summary for item {ItemId}: {SummaryLength} chars", itemId, summary.Length);
                await _mediator.Publish(new SummaryGeneratedEvent(itemId, summary), ct);
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "AI summary generation failed for item {ItemId}, continuing without summary", itemId);
            item.SetProcessingStatus(ProcessingStatus.Failed);
            await _unitOfWork.SaveChangesAsync(ct);
        }
    }
}
