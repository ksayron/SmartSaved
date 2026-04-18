namespace PKB.Application.Interfaces;

public interface IAiTextGenerator
{
    Task<string> GenerateAsync(
        string systemPrompt,
        string userMessage,
        AiModelTier tier = AiModelTier.Cheap,
        CancellationToken ct = default);
}

public enum AiModelTier
{
    Cheap,
    Smart
}
