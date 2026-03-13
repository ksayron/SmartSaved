using Hangfire;
using PKB.Application.DTOs;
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

    public KnowledgeItemService(
        IKnowledgeItemRepository itemRepo,
        ITagRepository tagRepo,
        IUnitOfWork unitOfWork,
        IBackgroundJobClient backgroundJobs)
    {
        _itemRepo = itemRepo;
        _tagRepo = tagRepo;
        _unitOfWork = unitOfWork;
        _backgroundJobs = backgroundJobs;
    }

    public async Task<ItemResponse> CreateItemAsync(Guid userId, CreateItemRequest request, CancellationToken ct = default)
    {
        var nextNumber = await _itemRepo.GetMaxItemNumberAsync(userId, ct) + 1;

        var item = request.Type switch
        {
            KnowledgeItemType.Link => KnowledgeItem.CreateLink(userId, nextNumber, request.SourceUrl!, request.TelegramChatId, request.Title),
            KnowledgeItemType.Note => KnowledgeItem.CreateNote(userId, nextNumber, request.Content!, request.TelegramChatId, request.Title),
            KnowledgeItemType.Pdf => KnowledgeItem.CreatePdf(userId, nextNumber, request.Title ?? "Untitled PDF", request.TelegramChatId),
            _ => throw new ArgumentException($"Unsupported item type: {request.Type}")
        };

        await _itemRepo.AddAsync(item, ct);
        await _unitOfWork.SaveChangesAsync(ct);

        // Enqueue background processing
        if (item.Type == KnowledgeItemType.Link)
        {
            var extractJobId = _backgroundJobs.Enqueue<IExtractArticleTextJob>(
                j => j.ExecuteAsync(item.Id, CancellationToken.None));
            _backgroundJobs.ContinueJobWith<IGenerateTagsJob>(extractJobId,
                j => j.ExecuteAsync(item.Id, CancellationToken.None));
        }
        else if (item.Type == KnowledgeItemType.Note)
        {
            _backgroundJobs.Enqueue<IGenerateTagsJob>(
                j => j.ExecuteAsync(item.Id, CancellationToken.None));
        }

        _backgroundJobs.Enqueue<IIndexItemForSearchJob>(
            j => j.ExecuteAsync(item.Id, CancellationToken.None));

        return MapToResponse(item);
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
            ReadingTimeMinutes = item.ReadingTimeMinutes,
            Status = item.Status,
            CreatedAt = item.CreatedAt,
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
