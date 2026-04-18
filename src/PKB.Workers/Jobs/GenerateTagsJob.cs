using Hangfire;
using MediatR;
using Microsoft.Extensions.Logging;
using PKB.Application.Events;
using PKB.Application.Interfaces;
using PKB.Application.Services;
using PKB.Domain.Entities;
using PKB.Domain.Enums;
using PKB.Domain.Interfaces;

namespace PKB.Workers.Jobs;

public class GenerateTagsJob : IGenerateTagsJob
{
    private readonly IKnowledgeItemRepository _itemRepo;
    private readonly ITagRepository _tagRepo;
    private readonly ITagGeneratorService _tagGenerator;
    private readonly IAiTextGenerator _aiGenerator;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IMediator _mediator;
    private readonly ILogger<GenerateTagsJob> _logger;

    private const string AiTagPrompt =
        "Проанализируй следующий текст и предложи 2-3 тега на русском языке. " +
        "Теги должны отражать основные темы и быть полезными для поиска. " +
        "Верни только теги через запятую, без символа # и без пояснений. " +
        "Пример ответа: алгоритмы, базы данных, python";

    public GenerateTagsJob(
        IKnowledgeItemRepository itemRepo,
        ITagRepository tagRepo,
        ITagGeneratorService tagGenerator,
        IAiTextGenerator aiGenerator,
        IUnitOfWork unitOfWork,
        IMediator mediator,
        ILogger<GenerateTagsJob> logger)
    {
        _itemRepo = itemRepo;
        _tagRepo = tagRepo;
        _tagGenerator = tagGenerator;
        _aiGenerator = aiGenerator;
        _unitOfWork = unitOfWork;
        _mediator = mediator;
        _logger = logger;
    }

    [AutomaticRetry(Attempts = 2)]
    public async Task ExecuteAsync(Guid itemId, CancellationToken ct)
    {
        var item = await _itemRepo.GetByIdAsync(itemId, ct);
        if (item is null)
        {
            _logger.LogWarning("Item {ItemId} not found for tag generation", itemId);
            return;
        }

        item.SetProcessingStatus(ProcessingStatus.Tagging);
        await _unitOfWork.SaveChangesAsync(ct);

        var textForTagging = item.ExtractedText ?? item.Content ?? item.Title;
        var allTagNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        // 1. AI-generated tags (primary)
        try
        {
            var inputText = textForTagging.Length > 3000 ? textForTagging[..3000] : textForTagging;
            var aiResponse = await _aiGenerator.GenerateAsync(AiTagPrompt, inputText, AiModelTier.Cheap, ct);
            var aiTags = aiResponse
                .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .Where(t => t.Length >= 2 && t.Length <= 50)
                .Take(5);
            foreach (var t in aiTags)
                allTagNames.Add(t.ToLowerInvariant().Trim());
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "AI tag generation failed for item {ItemId}, falling back to keywords", itemId);
        }

        // 2. Keyword fallback if AI produced nothing
        if (allTagNames.Count == 0)
        {
            var keywordTags = _tagGenerator.GenerateTags(textForTagging, 3);
            foreach (var t in keywordTags)
                allTagNames.Add(t);
        }

        // 3. File type tag
        var typeTag = item.Type switch
        {
            KnowledgeItemType.Pdf => "документ",
            KnowledgeItemType.Link => "ссылка",
            KnowledgeItemType.Note => "заметка",
            _ => null
        };
        if (typeTag != null) allTagNames.Add(typeTag);

        // 4. Source chat tag
        if (!string.IsNullOrWhiteSpace(item.SourceChatTitle))
            allTagNames.Add(item.SourceChatTitle.ToLowerInvariant().Trim());

        _logger.LogInformation("Generated {Count} tags for item {ItemId}: {Tags}",
            allTagNames.Count, itemId, string.Join(", ", allTagNames));

        var savedTags = new List<string>();
        foreach (var tagName in allTagNames)
        {
            var isAuto = true;
            var tag = await _tagRepo.GetByNameAsync(tagName, ct);
            if (tag is null)
            {
                tag = new Tag(tagName, isAuto);
                await _tagRepo.AddAsync(tag, ct);
            }

            var existingTags = await _tagRepo.GetTagsByItemIdAsync(itemId, ct);
            if (existingTags.All(t => t.Name != tag.Name))
            {
                await _tagRepo.AddItemTagAsync(new ItemTag(itemId, tag.Id), ct);
                savedTags.Add(tagName);
            }
        }

        item.SetProcessingStatus(ProcessingStatus.Indexing);
        await _unitOfWork.SaveChangesAsync(ct);

        await _mediator.Publish(new TagsGeneratedEvent(itemId, savedTags), ct);
    }
}
