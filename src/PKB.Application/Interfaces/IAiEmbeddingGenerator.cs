namespace PKB.Application.Interfaces;

public interface IAiEmbeddingGenerator
{
    Task<float[]> GenerateEmbeddingAsync(
        string text,
        CancellationToken ct = default);

    int Dimensions { get; }
}
