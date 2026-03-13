namespace PKB.Application.Interfaces;

public interface ITagGeneratorService
{
    IReadOnlyList<string> GenerateTags(string text, int maxTags = 5);
}
