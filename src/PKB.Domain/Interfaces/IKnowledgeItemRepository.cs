using PKB.Domain.Entities;
using PKB.Domain.Enums;

namespace PKB.Domain.Interfaces;

public interface IKnowledgeItemRepository
{
    Task<KnowledgeItem?> GetByIdAsync(Guid id, CancellationToken ct = default);
    Task<KnowledgeItem?> GetByUserItemNumberAsync(Guid userId, int itemNumber, CancellationToken ct = default);
    Task<int> GetMaxItemNumberAsync(Guid userId, CancellationToken ct = default);
    Task<IReadOnlyList<KnowledgeItem>> GetByUserIdAsync(
        Guid userId,
        ReadingStatus? status = null,
        int skip = 0,
        int take = 20,
        CancellationToken ct = default);
    Task<int> CountByUserIdAsync(Guid userId, DateTime? since = null, CancellationToken ct = default);
    Task<IReadOnlyList<KnowledgeItem>> GetByUserIdSinceAsync(
        Guid userId,
        DateTime since,
        CancellationToken ct = default);
    Task<KnowledgeItem?> GetRandomByUserIdAsync(Guid userId, CancellationToken ct = default);
    Task<IReadOnlyList<KnowledgeItem>> GetImportantByUserIdAsync(Guid userId, int skip = 0, int take = 20, CancellationToken ct = default);
    Task<IReadOnlyList<KnowledgeItem>> GetDeletedByUserIdAsync(Guid userId, int skip = 0, int take = 20, CancellationToken ct = default);
    Task<KnowledgeItem?> FindBySourceUrlAsync(Guid userId, string sourceUrl, CancellationToken ct = default);
    Task<int> CountByTypeAsync(Guid userId, KnowledgeItemType type, CancellationToken ct = default);
    Task AddAsync(KnowledgeItem item, CancellationToken ct = default);
    Task UpdateAsync(KnowledgeItem item, CancellationToken ct = default);
}
