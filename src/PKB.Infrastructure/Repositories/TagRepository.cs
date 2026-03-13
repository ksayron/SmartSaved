using Microsoft.EntityFrameworkCore;
using PKB.Domain.Entities;
using PKB.Domain.Interfaces;
using PKB.Infrastructure.Data;

namespace PKB.Infrastructure.Repositories;

public class TagRepository : ITagRepository
{
    private readonly PkbDbContext _db;

    public TagRepository(PkbDbContext db) => _db = db;

    public async Task<Tag?> GetByNameAsync(string name, CancellationToken ct = default)
        => await _db.Tags.FirstOrDefaultAsync(t => t.Name == name.ToLowerInvariant().Trim(), ct);

    public async Task AddAsync(Tag tag, CancellationToken ct = default)
        => await _db.Tags.AddAsync(tag, ct);

    public async Task AddItemTagAsync(ItemTag itemTag, CancellationToken ct = default)
        => await _db.ItemTags.AddAsync(itemTag, ct);

    public async Task<IReadOnlyList<Tag>> GetTagsByItemIdAsync(Guid itemId, CancellationToken ct = default)
        => await _db.ItemTags
            .Where(it => it.ItemId == itemId)
            .Select(it => it.Tag)
            .ToListAsync(ct);

    public async Task<IReadOnlyList<(string TagName, int Count)>> GetTopTagsByUserAsync(
        Guid userId, int count = 5, DateTime? since = null, CancellationToken ct = default)
    {
        var query = _db.ItemTags
            .Where(it => it.Item.UserId == userId);

        if (since.HasValue)
            query = query.Where(it => it.Item.CreatedAt >= since.Value);

        var results = await query
            .GroupBy(it => it.Tag.Name)
            .Select(g => new { TagName = g.Key, Count = g.Count() })
            .OrderByDescending(x => x.Count)
            .Take(count)
            .ToListAsync(ct);

        return results.Select(r => (r.TagName, r.Count)).ToList();
    }
}
