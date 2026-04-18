using Hangfire;
using MediatR;
using Microsoft.Extensions.Logging;
using PKB.Application.Events;
using PKB.Application.Services;
using PKB.Domain.Enums;
using PKB.Workers.Jobs;

namespace PKB.Workers.EventHandlers;

public class OnItemCreated_DispatchProcessing : INotificationHandler<ItemCreatedEvent>
{
    private readonly IBackgroundJobClient _jobs;
    private readonly ILogger<OnItemCreated_DispatchProcessing> _logger;

    public OnItemCreated_DispatchProcessing(
        IBackgroundJobClient jobs,
        ILogger<OnItemCreated_DispatchProcessing> logger)
    {
        _jobs = jobs;
        _logger = logger;
    }

    public Task Handle(ItemCreatedEvent notification, CancellationToken ct)
    {
        _logger.LogInformation("Item {ItemId} created (type={Type}), dispatching processing pipeline",
            notification.ItemId, notification.Type);

        switch (notification.Type)
        {
            case KnowledgeItemType.Link:
                // Links: extract text first, then MediatR events will chain summary + tags
                _jobs.Enqueue<IExtractArticleTextJob>(
                    j => j.ExecuteAsync(notification.ItemId, CancellationToken.None));
                break;

            case KnowledgeItemType.Note:
                // Notes: no extraction needed, go straight to summary + tags
                _jobs.Enqueue<IGenerateSummaryJob>(
                    j => j.ExecuteAsync(notification.ItemId, CancellationToken.None));
                _jobs.Enqueue<IGenerateTagsJob>(
                    j => j.ExecuteAsync(notification.ItemId, CancellationToken.None));
                break;

            case KnowledgeItemType.Pdf:
                // PDFs: extract text first (handled by ExtractArticleTextJob with PDF support)
                _jobs.Enqueue<IExtractArticleTextJob>(
                    j => j.ExecuteAsync(notification.ItemId, CancellationToken.None));
                break;
        }

        return Task.CompletedTask;
    }
}
