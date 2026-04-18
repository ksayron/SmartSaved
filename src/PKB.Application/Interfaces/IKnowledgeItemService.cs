using PKB.Application.DTOs;
using PKB.Domain.Enums;

namespace PKB.Application.Interfaces;

public interface IKnowledgeItemService
{
    Task<CreateItemResult> CreateItemAsync(Guid userId, CreateItemRequest request, CancellationToken ct = default);
    Task<IReadOnlyList<ItemResponse>> GetItemsAsync(Guid userId, ReadingStatus? status = null, int page = 1, int pageSize = 20, CancellationToken ct = default);
    Task<ItemResponse?> GetItemAsync(Guid itemId, CancellationToken ct = default);
    Task<ItemResponse?> GetItemByNumberAsync(Guid userId, int itemNumber, CancellationToken ct = default);
    Task<ItemResponse?> UpdateStatusAsync(Guid itemId, ReadingStatus status, CancellationToken ct = default);
    Task<ItemResponse?> AddTagAsync(Guid itemId, string tagName, CancellationToken ct = default);
    Task<ItemResponse?> GetRandomItemAsync(Guid userId, CancellationToken ct = default);
    Task<IReadOnlyList<ItemResponse>> GetImportantItemsAsync(Guid userId, int page = 1, int pageSize = 20, CancellationToken ct = default);
    Task<ItemResponse?> ToggleImportantAsync(Guid itemId, CancellationToken ct = default);
    Task<ItemResponse?> SoftDeleteAsync(Guid itemId, CancellationToken ct = default);
    Task<ItemResponse?> RestoreAsync(Guid itemId, CancellationToken ct = default);
    Task<StatsResponse> GetStatsAsync(Guid userId, CancellationToken ct = default);
}
