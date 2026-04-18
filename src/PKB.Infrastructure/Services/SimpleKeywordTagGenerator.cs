using PKB.Application.Interfaces;

namespace PKB.Infrastructure.Services;

public class SimpleKeywordTagGenerator : ITagGeneratorService
{
    private static readonly HashSet<string> StopWords = new(StringComparer.OrdinalIgnoreCase)
    {
        // English
        "the", "a", "an", "and", "or", "but", "in", "on", "at", "to", "for", "of", "with",
        "by", "from", "is", "are", "was", "were", "be", "been", "being", "have", "has", "had",
        "do", "does", "did", "will", "would", "could", "should", "may", "might", "can", "shall",
        "this", "that", "these", "those", "it", "its", "not", "no", "nor", "so", "if", "then",
        "than", "too", "very", "just", "about", "above", "after", "again", "all", "also", "am",
        "any", "because", "before", "between", "both", "each", "few", "get", "got", "here",
        "how", "into", "more", "most", "much", "must", "new", "now", "off", "old", "only",
        "other", "our", "out", "over", "own", "same", "she", "some", "such", "take", "tell",
        "their", "them", "there", "they", "through", "under", "until", "upon", "use", "using",
        "want", "way", "what", "when", "where", "which", "while", "who", "why", "you", "your",
        "one", "two", "three", "four", "five", "first", "second", "third", "last", "next",
        "make", "like", "long", "look", "many", "me", "my", "we", "he", "him", "his", "her",
        "up", "down", "back", "go", "come", "see", "know", "time", "day", "year", "work",
        "well", "even", "still", "said", "say", "made", "find", "part", "let", "end",
        // Russian
        "это", "как", "так", "что", "для", "при", "его", "она", "они", "оно", "мне", "мой",
        "моя", "моё", "мои", "тот", "тем", "чем", "вот", "бы", "ты", "уже", "них", "нет",
        "да", "есть", "все", "всё", "ещё", "или", "что", "бы", "был", "была", "было", "были",
        "быть", "будет", "будут", "где", "когда", "если", "между", "через", "после", "перед",
        "без", "над", "под", "про", "для", "очень", "тоже", "также", "более", "менее",
        "можно", "нужно", "надо", "только", "также", "именно", "поэтому", "кроме", "около",
        "чтобы", "этот", "этого", "этому", "этим", "этих", "свой", "свою", "своё", "свои",
        "них", "нас", "вас", "ним", "нам", "вам", "ней", "неё", "него", "ему", "ней",
        "она", "оно", "они", "мне", "тебе", "себя", "себе", "собой", "какой", "какая",
        "какие", "весь", "вся", "всё", "всех", "всем", "этой", "той", "которые", "который",
        "которая", "которое", "которого", "которому", "которым"
    };

    public IReadOnlyList<string> GenerateTags(string text, int maxTags = 5)
    {
        if (string.IsNullOrWhiteSpace(text))
            return Array.Empty<string>();

        var words = text
            .ToLowerInvariant()
            .Split(new[] { ' ', '\t', '\n', '\r', '.', ',', ';', ':', '!', '?', '(', ')', '[', ']', '{', '}', '"', '\'', '/', '\\', '-', '_', '<', '>', '=', '+', '*', '&', '#', '@' },
                StringSplitOptions.RemoveEmptyEntries)
            .Where(w => w.Length >= 3 && w.Length <= 30)
            .Where(w => !StopWords.Contains(w))
            .Where(w => !w.All(char.IsDigit));

        var frequency = new Dictionary<string, int>();
        foreach (var word in words)
        {
            frequency[word] = frequency.GetValueOrDefault(word) + 1;
        }

        return frequency
            .OrderByDescending(kvp => kvp.Value)
            .Take(maxTags)
            .Select(kvp => kvp.Key)
            .ToList();
    }
}
