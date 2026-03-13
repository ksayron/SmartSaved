using PKB.Application.DTOs;
using PKB.Application.Interfaces;
using PKB.Domain.Enums;
using PKB.Domain.Interfaces;

namespace PKB.Application.Services;

public class DigestService : IDigestService
{
    private readonly IKnowledgeItemRepository _itemRepo;
    private readonly ITagRepository _tagRepo;

    public DigestService(IKnowledgeItemRepository itemRepo, ITagRepository tagRepo)
    {
        _itemRepo = itemRepo;
        _tagRepo = tagRepo;
    }

    public async Task<DigestResponse> GenerateDigestAsync(Guid userId, CancellationToken ct = default)
    {
        var since = DateTime.UtcNow.AddDays(-7);
        var items = await _itemRepo.GetByUserIdSinceAsync(userId, since, ct);
        var topTags = await _tagRepo.GetTopTagsByUserAsync(userId, 5, since, ct);

        return new DigestResponse
        {
            TotalItems = items.Count,
            ArticleCount = items.Count(i => i.Type == KnowledgeItemType.Link),
            NoteCount = items.Count(i => i.Type == KnowledgeItemType.Note),
            PdfCount = items.Count(i => i.Type == KnowledgeItemType.Pdf),
            UnreadCount = items.Count(i => i.Status == ReadingStatus.Unread),
            EstimatedReadingTimeMinutes = items
                .Where(i => i.ReadingTimeMinutes.HasValue)
                .Sum(i => i.ReadingTimeMinutes!.Value),
            TopTags = topTags.Select(t => new TagCount { Name = t.TagName, Count = t.Count }).ToList(),
            PeriodStart = since,
            PeriodEnd = DateTime.UtcNow
        };
    }
}
