using PKB.Domain.Entities;

namespace PKB.Domain.Interfaces;

public interface ITagRepository
{
    Task<Tag?> GetByNameAsync(string name, CancellationToken ct = default);
    Task AddAsync(Tag tag, CancellationToken ct = default);
    Task AddItemTagAsync(ItemTag itemTag, CancellationToken ct = default);
    Task<IReadOnlyList<Tag>> GetTagsByItemIdAsync(Guid itemId, CancellationToken ct = default);
    Task<IReadOnlyList<(string TagName, int Count)>> GetTopTagsByUserAsync(
        Guid userId, int count = 5, DateTime? since = null, CancellationToken ct = default);
}
