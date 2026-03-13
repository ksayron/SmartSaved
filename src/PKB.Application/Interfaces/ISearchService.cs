using PKB.Application.DTOs;
using PKB.Domain.Entities;

namespace PKB.Application.Interfaces;

public interface ISearchService
{
    Task IndexItemAsync(KnowledgeItem item, IReadOnlyList<string> tags, CancellationToken ct = default);
    Task<IReadOnlyList<SearchResultResponse>> SearchAsync(Guid userId, string query, CancellationToken ct = default);
}
