using PKB.Domain.Enums;

namespace PKB.Application.DTOs;

public class CreateItemRequest
{
    public KnowledgeItemType Type { get; set; }
    public string? SourceUrl { get; set; }
    public string? Content { get; set; }
    public string? Title { get; set; }
    public long? TelegramChatId { get; set; }
}
