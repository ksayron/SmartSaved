using Hangfire;
using MediatR;
using Microsoft.Extensions.Logging;
using PKB.Application.Events;
using PKB.Application.Services;
using PKB.Workers.Jobs;

namespace PKB.Workers.EventHandlers;

public class OnTextExtracted_EnqueueSummary : INotificationHandler<TextExtractedEvent>
{
    private readonly IBackgroundJobClient _jobs;
    private readonly ILogger<OnTextExtracted_EnqueueSummary> _logger;

    public OnTextExtracted_EnqueueSummary(IBackgroundJobClient jobs, ILogger<OnTextExtracted_EnqueueSummary> logger)
    {
        _jobs = jobs;
        _logger = logger;
    }

    public Task Handle(TextExtractedEvent notification, CancellationToken ct)
    {
        _logger.LogInformation("Text extracted for {ItemId}, enqueuing summary job", notification.ItemId);
        _jobs.Enqueue<IGenerateSummaryJob>(j => j.ExecuteAsync(notification.ItemId, CancellationToken.None));
        return Task.CompletedTask;
    }
}

public class OnTextExtracted_EnqueueTags : INotificationHandler<TextExtractedEvent>
{
    private readonly IBackgroundJobClient _jobs;
    private readonly ILogger<OnTextExtracted_EnqueueTags> _logger;

    public OnTextExtracted_EnqueueTags(IBackgroundJobClient jobs, ILogger<OnTextExtracted_EnqueueTags> logger)
    {
        _jobs = jobs;
        _logger = logger;
    }

    public Task Handle(TextExtractedEvent notification, CancellationToken ct)
    {
        _logger.LogInformation("Text extracted for {ItemId}, enqueuing tag generation job", notification.ItemId);
        _jobs.Enqueue<IGenerateTagsJob>(j => j.ExecuteAsync(notification.ItemId, CancellationToken.None));
        return Task.CompletedTask;
    }
}
