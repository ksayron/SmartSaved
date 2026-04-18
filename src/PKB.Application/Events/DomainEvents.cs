using MediatR;
using PKB.Domain.Enums;

namespace PKB.Application.Events;

public record ItemCreatedEvent(Guid ItemId, Guid UserId, KnowledgeItemType Type) : INotification;

public record TextExtractedEvent(Guid ItemId, string ExtractedText) : INotification;

public record SummaryGeneratedEvent(Guid ItemId, string Summary) : INotification;

public record TagsGeneratedEvent(Guid ItemId, List<string> Tags) : INotification;
