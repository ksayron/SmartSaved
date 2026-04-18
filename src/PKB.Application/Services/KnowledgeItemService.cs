using Hangfire;
using MediatR;
using PKB.Application.DTOs;
using PKB.Application.Events;
using PKB.Application.Interfaces;
using PKB.Domain.Entities;
using PKB.Domain.Enums;
using PKB.Domain.Interfaces;

namespace PKB.Application.Services;

public class KnowledgeItemService : IKnowledgeItemService
{
    private readonly IKnowledgeItemRepository _itemRepo;
    private readonly ITagRepository _tagRepo;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IBackgroundJobClient _backgroundJobs;
    private readonly IMediator _mediator;

    public KnowledgeItemService(
        IKnowledgeItemRepository itemRepo,
        ITagRepository tagRepo,
        IUnitOfWork unitOfWork,
        IBackgroundJobClient backgroundJobs,
        IMediator mediator)
    {
        _itemRepo = itemRepo;
        _tagRepo = tagRepo;
        _unitOfWork = unitOfWork;
        _backgroundJobs = backgroundJobs;
        _mediator = mediator;
    }

    public async Task<CreateItemResult> CreateItemAsync(Guid userId, CreateItemRequest request, CancellationToken ct = default)
    {
        // Duplicate detection for links
        if (request.Type == KnowledgeItemType.Link && !string.IsNullOrEmpty(request.SourceUrl))
        {
            var existing = await _itemRepo.FindBySourceUrlAsync(userId, request.SourceUrl, ct);
            if (existing != null)
            {
                return new CreateItemResult
                {
                    Item = MapToResponse(existing),
                    IsDuplicate = true,
                    ExistingItem = MapToResponse(existing)
                };
            }
        }

        var nextNumber = await _itemRepo.GetMaxItemNumberAsync(userId, ct) + 1;

        var item = request.Type switch
        {
            KnowledgeItemType.Link => KnowledgeItem.CreateLink(userId, nextNumber, request.SourceUrl!, request.TelegramChatId, request.Title),
            KnowledgeItemType.Note => KnowledgeItem.CreateNote(userId, nextNumber, request.Content!, request.TelegramChatId, request.Title),
            KnowledgeItemType.Pdf => KnowledgeItem.CreatePdf(userId, nextNumber, request.Title ?? "Untitled PDF", request.TelegramChatId),
            _ => throw new ArgumentException($"Unsupported item type: {request.Type}")
        };

        item.SetProcessingStatus(ProcessingStatus.Pending);
        await _itemRepo.AddAsync(item, ct);
        await _unitOfWork.SaveChangesAsync(ct);

        // Publish event — handlers in PKB.Workers dispatch the appropriate jobs
        await _mediator.Publish(new ItemCreatedEvent(item.Id, userId, item.Type), ct);

        return new CreateItemResult
        {
            Item = MapToResponse(item),
            IsDuplicate = false
        };
    }

    public async Task<IReadOnlyList<ItemResponse>> GetItemsAsync(
        Guid userId, ReadingStatus? status = null, int page = 1, int pageSize = 20, CancellationToken ct = default)
    {
        var skip = (page - 1) * pageSize;
        var items = await _itemRepo.GetByUserIdAsync(userId, status, skip, pageSize, ct);
        return items.Select(MapToResponse).ToList();
    }

    public async Task<ItemResponse?> GetItemAsync(Guid itemId, CancellationToken ct = default)
    {
        var item = await _itemRepo.GetByIdAsync(itemId, ct);
        return item is null ? null : MapToResponse(item);
    }

    public async Task<ItemResponse?> GetItemByNumberAsync(Guid userId, int itemNumber, CancellationToken ct = default)
    {
        var item = await _itemRepo.GetByUserItemNumberAsync(userId, itemNumber, ct);
        return item is null ? null : MapToResponse(item);
    }

    public async Task<ItemResponse?> UpdateStatusAsync(Guid itemId, ReadingStatus status, CancellationToken ct = default)
    {
        var item = await _itemRepo.GetByIdAsync(itemId, ct);
        if (item is null) return null;

        item.UpdateStatus(status);
        await _unitOfWork.SaveChangesAsync(ct);
        return MapToResponse(item);
    }

    public async Task<ItemResponse?> AddTagAsync(Guid itemId, string tagName, CancellationToken ct = default)
    {
        var item = await _itemRepo.GetByIdAsync(itemId, ct);
        if (item is null) return null;

        var normalizedName = tagName.ToLowerInvariant().Trim();
        var tag = await _tagRepo.GetByNameAsync(normalizedName, ct);
        if (tag is null)
        {
            tag = new Tag(normalizedName);
            await _tagRepo.AddAsync(tag, ct);
        }

        var existingTags = await _tagRepo.GetTagsByItemIdAsync(itemId, ct);
        if (existingTags.All(t => t.Name != normalizedName))
        {
            await _tagRepo.AddItemTagAsync(new ItemTag(itemId, tag.Id), ct);
        }

        await _unitOfWork.SaveChangesAsync(ct);

        // Re-index for search
        _backgroundJobs.Enqueue<IIndexItemForSearchJob>(
            j => j.ExecuteAsync(itemId, CancellationToken.None));

        var updated = await _itemRepo.GetByIdAsync(itemId, ct);
        return MapToResponse(updated!);
    }

    public async Task<ItemResponse?> GetRandomItemAsync(Guid userId, CancellationToken ct = default)
    {
        var item = await _itemRepo.GetRandomByUserIdAsync(userId, ct);
        return item is null ? null : MapToResponse(item);
    }

    public async Task<IReadOnlyList<ItemResponse>> GetImportantItemsAsync(Guid userId, int page = 1, int pageSize = 20, CancellationToken ct = default)
    {
        var skip = (page - 1) * pageSize;
        var items = await _itemRepo.GetImportantByUserIdAsync(userId, skip, pageSize, ct);
        return items.Select(MapToResponse).ToList();
    }

    public async Task<ItemResponse?> ToggleImportantAsync(Guid itemId, CancellationToken ct = default)
    {
        var item = await _itemRepo.GetByIdAsync(itemId, ct);
        if (item is null) return null;

        item.ToggleImportant();
        await _unitOfWork.SaveChangesAsync(ct);
        return MapToResponse(item);
    }

    public async Task<ItemResponse?> SoftDeleteAsync(Guid itemId, CancellationToken ct = default)
    {
        var item = await _itemRepo.GetByIdAsync(itemId, ct);
        if (item is null) return null;

        item.SoftDelete();
        await _unitOfWork.SaveChangesAsync(ct);
        return MapToResponse(item);
    }

    public async Task<ItemResponse?> RestoreAsync(Guid itemId, CancellationToken ct = default)
    {
        var item = await _itemRepo.GetByIdAsync(itemId, ct);
        if (item is null) return null;

        item.Restore();
        await _unitOfWork.SaveChangesAsync(ct);
        return MapToResponse(item);
    }

    public async Task<StatsResponse> GetStatsAsync(Guid userId, CancellationToken ct = default)
    {
        var total = await _itemRepo.CountByUserIdAsync(userId, ct: ct);
        var links = await _itemRepo.CountByTypeAsync(userId, KnowledgeItemType.Link, ct);
        var notes = await _itemRepo.CountByTypeAsync(userId, KnowledgeItemType.Note, ct);
        var pdfs = await _itemRepo.CountByTypeAsync(userId, KnowledgeItemType.Pdf, ct);
        var important = (await _itemRepo.GetImportantByUserIdAsync(userId, 0, int.MaxValue, ct)).Count;
        var unread = (await _itemRepo.GetByUserIdAsync(userId, ReadingStatus.Unread, 0, int.MaxValue, ct)).Count;

        return new StatsResponse
        {
            TotalItems = total,
            LinkCount = links,
            NoteCount = notes,
            PdfCount = pdfs,
            UnreadCount = unread,
            ImportantCount = important
        };
    }

    private static ItemResponse MapToResponse(KnowledgeItem item)
    {
        return new ItemResponse
        {
            Id = item.Id,
            ItemNumber = item.ItemNumber,
            Type = item.Type,
            Title = item.Title,
            Content = item.Content,
            SourceUrl = item.SourceUrl,
            Summary = item.Summary,
            ReadingTimeMinutes = item.ReadingTimeMinutes,
            Status = item.Status,
            ProcessingStatus = item.ProcessingStatus,
            IsImportant = item.IsImportant,
            CreatedAt = item.CreatedAt,
            DeletedAt = item.DeletedAt,
            Tags = item.ItemTags.Select(it => it.Tag.Name).ToList()
        };
    }
}

// Job interfaces for Hangfire to resolve via DI
public interface IExtractArticleTextJob
{
    Task ExecuteAsync(Guid itemId, CancellationToken ct);
}

public interface IGenerateTagsJob
{
    Task ExecuteAsync(Guid itemId, CancellationToken ct);
}

public interface IIndexItemForSearchJob
{
    Task ExecuteAsync(Guid itemId, CancellationToken ct);
}
