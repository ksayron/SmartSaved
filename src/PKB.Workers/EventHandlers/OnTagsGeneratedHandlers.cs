using Hangfire;
using MediatR;
using Microsoft.Extensions.Logging;
using PKB.Application.Events;
using PKB.Application.Services;
using PKB.Domain.Enums;
using PKB.Domain.Interfaces;

namespace PKB.Workers.EventHandlers;

public class OnTagsGenerated_IndexAndFinalize : INotificationHandler<TagsGeneratedEvent>
{
    private readonly IBackgroundJobClient _jobs;
    private readonly IKnowledgeItemRepository _itemRepo;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ILogger<OnTagsGenerated_IndexAndFinalize> _logger;

    public OnTagsGenerated_IndexAndFinalize(
        IBackgroundJobClient jobs,
        IKnowledgeItemRepository itemRepo,
        IUnitOfWork unitOfWork,
        ILogger<OnTagsGenerated_IndexAndFinalize> logger)
    {
        _jobs = jobs;
        _itemRepo = itemRepo;
        _unitOfWork = unitOfWork;
        _logger = logger;
    }

    public async Task Handle(TagsGeneratedEvent notification, CancellationToken ct)
    {
        _logger.LogInformation("Tags generated for {ItemId}, indexing and finalizing", notification.ItemId);

        // Re-index
        _jobs.Enqueue<IIndexItemForSearchJob>(
            j => j.ExecuteAsync(notification.ItemId, CancellationToken.None));

        // Mark processing as done
        var item = await _itemRepo.GetByIdAsync(notification.ItemId, ct);
        if (item is not null)
        {
            item.SetProcessingStatus(ProcessingStatus.Done);
            await _unitOfWork.SaveChangesAsync(ct);
        }
    }
}
