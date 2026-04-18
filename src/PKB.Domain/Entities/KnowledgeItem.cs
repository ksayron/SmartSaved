using PKB.Domain.Enums;

namespace PKB.Domain.Entities;

public class KnowledgeItem
{
    public Guid Id { get; private set; }
    public Guid UserId { get; private set; }
    public int ItemNumber { get; private set; }
    public long? TelegramChatId { get; private set; }
    public KnowledgeItemType Type { get; private set; }
    public string Title { get; private set; } = string.Empty;
    public string? Content { get; private set; }
    public string? Summary { get; private set; }
    public string? ExtractedText { get; private set; }
    public string? SourceUrl { get; private set; }
    public int? ReadingTimeMinutes { get; private set; }
    public ReadingStatus Status { get; private set; }
    public ProcessingStatus ProcessingStatus { get; private set; }
    public bool IsImportant { get; private set; }
    public long? SourceChatId { get; private set; }
    public string? SourceChatTitle { get; private set; }
    public string? FilePath { get; private set; }
    public long FileSizeBytes { get; private set; }
    public DateTime CreatedAt { get; private set; }
    public DateTime? DeletedAt { get; private set; }

    public User User { get; private set; } = null!;
    public ICollection<ItemTag> ItemTags { get; private set; } = new List<ItemTag>();

    private KnowledgeItem() { }

    public static KnowledgeItem CreateLink(Guid userId, int itemNumber, string sourceUrl, long? telegramChatId = null, string? title = null)
    {
        return new KnowledgeItem
        {
            Id = Guid.NewGuid(),
            UserId = userId,
            ItemNumber = itemNumber,
            TelegramChatId = telegramChatId,
            Type = KnowledgeItemType.Link,
            SourceUrl = sourceUrl,
            Title = title ?? sourceUrl,
            Status = ReadingStatus.Unread,
            CreatedAt = DateTime.UtcNow
        };
    }

    public static KnowledgeItem CreateNote(Guid userId, int itemNumber, string content, long? telegramChatId = null, string? title = null)
    {
        return new KnowledgeItem
        {
            Id = Guid.NewGuid(),
            UserId = userId,
            ItemNumber = itemNumber,
            TelegramChatId = telegramChatId,
            Type = KnowledgeItemType.Note,
            Content = content,
            Title = title ?? (content.Length > 80 ? content[..80] : content),
            Status = ReadingStatus.Unread,
            CreatedAt = DateTime.UtcNow
        };
    }

    public static KnowledgeItem CreatePdf(Guid userId, int itemNumber, string title, long? telegramChatId = null, string? filePath = null)
    {
        return new KnowledgeItem
        {
            Id = Guid.NewGuid(),
            UserId = userId,
            ItemNumber = itemNumber,
            TelegramChatId = telegramChatId,
            Type = KnowledgeItemType.Pdf,
            Title = title,
            Content = filePath,
            Status = ReadingStatus.Unread,
            CreatedAt = DateTime.UtcNow
        };
    }

    public void SetExtractedText(string text, int readingTimeMinutes)
    {
        ExtractedText = text;
        ReadingTimeMinutes = readingTimeMinutes;
    }

    public void UpdateTitle(string title) => Title = title;
    public void UpdateStatus(ReadingStatus status) => Status = status;
    public void SetSummary(string summary) => Summary = summary;
    public void SetProcessingStatus(ProcessingStatus status) => ProcessingStatus = status;
    public void ToggleImportant() => IsImportant = !IsImportant;
    public void SoftDelete() => DeletedAt = DateTime.UtcNow;
    public void Restore() => DeletedAt = null;
    public void SetSourceChat(long chatId, string? chatTitle)
    {
        SourceChatId = chatId;
        SourceChatTitle = chatTitle;
    }
}
