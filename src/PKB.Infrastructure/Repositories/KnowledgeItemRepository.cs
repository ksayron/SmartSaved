using Microsoft.EntityFrameworkCore;
using PKB.Domain.Entities;
using PKB.Domain.Enums;
using PKB.Domain.Interfaces;
using PKB.Infrastructure.Data;

namespace PKB.Infrastructure.Repositories;

public class KnowledgeItemRepository : IKnowledgeItemRepository
{
    private readonly PkbDbContext _db;

    public KnowledgeItemRepository(PkbDbContext db) => _db = db;

    public async Task<KnowledgeItem?> GetByIdAsync(Guid id, CancellationToken ct = default)
        => await _db.KnowledgeItems
            .Include(k => k.ItemTags).ThenInclude(it => it.Tag)
            .FirstOrDefaultAsync(k => k.Id == id, ct);

    public async Task<KnowledgeItem?> GetByUserItemNumberAsync(Guid userId, int itemNumber, CancellationToken ct = default)
        => await _db.KnowledgeItems
            .Include(k => k.ItemTags).ThenInclude(it => it.Tag)
            .FirstOrDefaultAsync(k => k.UserId == userId && k.ItemNumber == itemNumber, ct);

    public async Task<int> GetMaxItemNumberAsync(Guid userId, CancellationToken ct = default)
    {
        var max = await _db.KnowledgeItems
            .Where(k => k.UserId == userId)
            .MaxAsync(k => (int?)k.ItemNumber, ct);
        return max ?? 0;
    }

    public async Task<IReadOnlyList<KnowledgeItem>> GetByUserIdAsync(
        Guid userId, ReadingStatus? status = null, int skip = 0, int take = 20, CancellationToken ct = default)
    {
        var query = _db.KnowledgeItems
            .Include(k => k.ItemTags).ThenInclude(it => it.Tag)
            .Where(k => k.UserId == userId);

        if (status.HasValue)
            query = query.Where(k => k.Status == status.Value);

        return await query
            .OrderByDescending(k => k.CreatedAt)
            .Skip(skip)
            .Take(take)
            .ToListAsync(ct);
    }

    public async Task<int> CountByUserIdAsync(Guid userId, DateTime? since = null, CancellationToken ct = default)
    {
        var query = _db.KnowledgeItems.Where(k => k.UserId == userId);
        if (since.HasValue)
            query = query.Where(k => k.CreatedAt >= since.Value);
        return await query.CountAsync(ct);
    }

    public async Task<IReadOnlyList<KnowledgeItem>> GetByUserIdSinceAsync(
        Guid userId, DateTime since, CancellationToken ct = default)
        => await _db.KnowledgeItems
            .Include(k => k.ItemTags).ThenInclude(it => it.Tag)
            .Where(k => k.UserId == userId && k.CreatedAt >= since)
            .OrderByDescending(k => k.CreatedAt)
            .ToListAsync(ct);

    public async Task<KnowledgeItem?> GetRandomByUserIdAsync(Guid userId, CancellationToken ct = default)
        => await _db.KnowledgeItems
            .Include(k => k.ItemTags).ThenInclude(it => it.Tag)
            .Where(k => k.UserId == userId && k.DeletedAt == null)
            .OrderBy(_ => EF.Functions.Random())
            .FirstOrDefaultAsync(ct);

    public async Task<IReadOnlyList<KnowledgeItem>> GetImportantByUserIdAsync(Guid userId, int skip = 0, int take = 20, CancellationToken ct = default)
        => await _db.KnowledgeItems
            .Include(k => k.ItemTags).ThenInclude(it => it.Tag)
            .Where(k => k.UserId == userId && k.IsImportant && k.DeletedAt == null)
            .OrderByDescending(k => k.CreatedAt)
            .Skip(skip).Take(take)
            .ToListAsync(ct);

    public async Task<IReadOnlyList<KnowledgeItem>> GetDeletedByUserIdAsync(Guid userId, int skip = 0, int take = 20, CancellationToken ct = default)
        => await _db.KnowledgeItems
            .Include(k => k.ItemTags).ThenInclude(it => it.Tag)
            .Where(k => k.UserId == userId && k.DeletedAt != null)
            .OrderByDescending(k => k.DeletedAt)
            .Skip(skip).Take(take)
            .ToListAsync(ct);

    public async Task<KnowledgeItem?> FindBySourceUrlAsync(Guid userId, string sourceUrl, CancellationToken ct = default)
        => await _db.KnowledgeItems
            .Include(k => k.ItemTags).ThenInclude(it => it.Tag)
            .Where(k => k.UserId == userId && k.SourceUrl == sourceUrl && k.DeletedAt == null)
            .FirstOrDefaultAsync(ct);

    public async Task<int> CountByTypeAsync(Guid userId, KnowledgeItemType type, CancellationToken ct = default)
        => await _db.KnowledgeItems
            .Where(k => k.UserId == userId && k.Type == type && k.DeletedAt == null)
            .CountAsync(ct);

    public async Task AddAsync(KnowledgeItem item, CancellationToken ct = default)
        => await _db.KnowledgeItems.AddAsync(item, ct);

    public Task UpdateAsync(KnowledgeItem item, CancellationToken ct = default)
    {
        _db.KnowledgeItems.Update(item);
        return Task.CompletedTask;
    }
}
