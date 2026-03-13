using PKB.Application.DTOs;

namespace PKB.Application.Interfaces;

public interface IDigestService
{
    Task<DigestResponse> GenerateDigestAsync(Guid userId, CancellationToken ct = default);
}
