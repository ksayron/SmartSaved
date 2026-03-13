namespace PKB.Domain.Entities;

public class User
{
    public Guid Id { get; private set; }
    public long TelegramId { get; private set; }
    public DateTime CreatedAt { get; private set; }

    public ICollection<KnowledgeItem> Items { get; private set; } = new List<KnowledgeItem>();

    private User() { }

    public User(long telegramId)
    {
        Id = Guid.NewGuid();
        TelegramId = telegramId;
        CreatedAt = DateTime.UtcNow;
    }
}
