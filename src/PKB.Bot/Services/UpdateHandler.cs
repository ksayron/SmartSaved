using System.Text.RegularExpressions;
using Microsoft.Extensions.Logging;
using Telegram.Bot;
using Telegram.Bot.Types;
using Telegram.Bot.Types.Enums;
using Telegram.Bot.Types.ReplyMarkups;

namespace PKB.Bot.Services;

public class UpdateHandler
{
    private readonly ITelegramBotClient _bot;
    private readonly PkbApiClient _api;
    private readonly ILogger<UpdateHandler> _logger;

    private static readonly Regex UrlRegex = new(
        @"https?://[^\s]+",
        RegexOptions.Compiled | RegexOptions.IgnoreCase);

    public UpdateHandler(ITelegramBotClient bot, PkbApiClient api, ILogger<UpdateHandler> logger)
    {
        _bot = bot;
        _api = api;
        _logger = logger;
    }

    public async Task HandleUpdateAsync(Update update, CancellationToken ct)
    {
        try
        {
            if (update.CallbackQuery is { } callback)
            {
                await HandleCallbackQuery(callback, ct);
                return;
            }

            if (update.Message is not { } message) return;
            if (message.From is null) return;

            var telegramId = message.From.Id;
            var chatId = message.Chat.Id;
            var text = message.Text ?? message.Caption ?? string.Empty;

            if (text.StartsWith('/'))
            {
                await HandleCommand(telegramId, chatId, text, ct);
            }
            else if (message.Document is { } doc &&
                     (doc.MimeType == "application/pdf" ||
                      doc.FileName?.EndsWith(".pdf", StringComparison.OrdinalIgnoreCase) == true))
            {
                await HandlePdfMessage(telegramId, chatId, doc.FileName ?? "document.pdf", message, ct);
            }
            else if (!string.IsNullOrWhiteSpace(text))
            {
                await HandleTextMessage(telegramId, chatId, text, message, ct);
            }
        }
        catch (Exception ex)
        {
            var chatId = update.Message?.Chat.Id ?? update.CallbackQuery?.Message?.Chat.Id;
            if (chatId.HasValue)
            {
                _logger.LogError(ex, "Error handling update");
                await _bot.SendMessage(chatId.Value, "Что-то пошло не так. Попробуйте ещё раз.", cancellationToken: ct);
            }
        }
    }

    private async Task HandleCallbackQuery(CallbackQuery callback, CancellationToken ct)
    {
        if (callback.Data is null || callback.Message is null || callback.From is null) return;

        var telegramId = callback.From.Id;
        var chatId = callback.Message.Chat.Id;
        var data = callback.Data;

        var parts = data.Split(':', 2);
        if (parts.Length != 2 || !Guid.TryParse(parts[1], out var itemId))
        {
            await _bot.AnswerCallbackQuery(callback.Id, "Неизвестное действие", cancellationToken: ct);
            return;
        }

        var action = parts[0];

        switch (action)
        {
            case "important":
            {
                var item = await _api.ToggleImportantAsync(telegramId, itemId);
                if (item is not null)
                {
                    var label = item.IsImportant ? "Добавлено в важные" : "Убрано из важных";
                    await _bot.AnswerCallbackQuery(callback.Id, label, cancellationToken: ct);
                    await UpdateItemMessage(chatId, callback.Message.MessageId, item, ct);
                }
                break;
            }
            case "read":
            {
                var item = await _api.UpdateStatusAsync(telegramId, itemId, "Completed");
                if (item is not null)
                {
                    await _bot.AnswerCallbackQuery(callback.Id, "Отмечено как прочитано", cancellationToken: ct);
                    await UpdateItemMessage(chatId, callback.Message.MessageId, item, ct);
                }
                break;
            }
            case "delete":
            {
                var item = await _api.SoftDeleteAsync(telegramId, itemId);
                if (item is not null)
                {
                    await _bot.AnswerCallbackQuery(callback.Id, "Удалено", cancellationToken: ct);
                    await _bot.EditMessageText(chatId, callback.Message.MessageId,
                        $"Удалено `#{item.ItemNumber}` \"{EscapeMarkdown(item.Title)}\"\n/restore #{item.ItemNumber} — восстановить",
                        parseMode: ParseMode.Markdown, cancellationToken: ct);
                }
                break;
            }
            default:
                await _bot.AnswerCallbackQuery(callback.Id, "Неизвестное действие", cancellationToken: ct);
                break;
        }
    }

    private async Task HandleCommand(long telegramId, long chatId, string text, CancellationToken ct)
    {
        var parts = text.Split(' ', 2);
        var command = parts[0].ToLowerInvariant().Split('@')[0];
        var args = parts.Length > 1 ? parts[1].Trim() : string.Empty;

        switch (command)
        {
            case "/start":
                await _bot.SendMessage(chatId,
                    "Добро пожаловать в SmartSaved!\n\n" +
                    "Отправляйте мне ссылки, заметки или PDF — я сохраню и организую всё для вас.\n\n" +
                    "Команды:\n" +
                    "/search <запрос> — поиск в базе знаний\n" +
                    "/queue — очередь на чтение\n" +
                    "/random — случайный элемент\n" +
                    "/important — важные элементы\n" +
                    "/stats — статистика\n" +
                    "/mark\\_read #N — отметить прочитанным\n" +
                    "/mark\\_reading #N — читаю сейчас\n" +
                    "/tag #N тег — добавить тег\n" +
                    "/delete #N — удалить\n" +
                    "/restore #N — восстановить\n" +
                    "/digest — еженедельный дайджест\n" +
                    "/help — справка",
                    parseMode: ParseMode.Markdown, cancellationToken: ct);
                break;

            case "/help":
                await _bot.SendMessage(chatId,
                    "Просто отправьте мне ссылку или текст — я сохраню.\n\n" +
                    "/search <запрос> — поиск\n" +
                    "/queue — очередь чтения\n" +
                    "/random — случайный элемент\n" +
                    "/important — важные\n" +
                    "/stats — статистика\n" +
                    "/mark\\_read #N — прочитано\n" +
                    "/mark\\_reading #N — читаю\n" +
                    "/tag #N тег — добавить тег\n" +
                    "/delete #N — удалить\n" +
                    "/restore #N — восстановить\n" +
                    "/digest — дайджест",
                    parseMode: ParseMode.Markdown, cancellationToken: ct);
                break;

            case "/search":
                await HandleSearch(telegramId, chatId, args, ct);
                break;

            case "/queue":
                await HandleQueue(telegramId, chatId, ct);
                break;

            case "/random":
                await HandleRandom(telegramId, chatId, ct);
                break;

            case "/important":
                await HandleImportant(telegramId, chatId, ct);
                break;

            case "/stats":
                await HandleStats(telegramId, chatId, ct);
                break;

            case "/mark_read":
                await HandleMarkStatus(telegramId, chatId, args, "Completed", ct);
                break;

            case "/mark_reading":
                await HandleMarkStatus(telegramId, chatId, args, "Reading", ct);
                break;

            case "/tag":
                await HandleTag(telegramId, chatId, args, ct);
                break;

            case "/delete":
                await HandleDelete(telegramId, chatId, args, ct);
                break;

            case "/restore":
                await HandleRestore(telegramId, chatId, args, ct);
                break;

            case "/digest":
                await HandleDigest(telegramId, chatId, ct);
                break;

            default:
                await _bot.SendMessage(chatId, "Неизвестная команда. /help — список команд.",
                    cancellationToken: ct);
                break;
        }
    }

    private async Task HandleTextMessage(long telegramId, long chatId, string text, Message message, CancellationToken ct)
    {
        var urlMatch = UrlRegex.Match(text);

        // Extract forwarded message source info
        string? sourceChatTitle = null;
        if (message.ForwardOrigin is MessageOriginChannel channel)
            sourceChatTitle = channel.Chat.Title;
        else if (message.ForwardOrigin is MessageOriginChat chat)
            sourceChatTitle = chat.SenderChat.Title;

        if (urlMatch.Success)
        {
            var result = await _api.CreateItemAsync(telegramId, new CreateItemApiRequest
            {
                Type = "Link",
                SourceUrl = urlMatch.Value,
                TelegramChatId = chatId
            });

            if (result is not null)
            {
                if (result.IsDuplicate && result.ExistingItem is { } existing)
                {
                    var ago = FormatTimeAgo(existing.CreatedAt);
                    var statusText = existing.Status switch
                    {
                        "Completed" => "Ты уже прочитал это.",
                        "Reading" => "Ты сейчас это читаешь.",
                        _ => $"Сохранено {ago}, ещё не прочитано."
                    };
                    await _bot.SendMessage(chatId,
                        $"🔄 Эта ссылка уже сохранена как `#{existing.ItemNumber}` — {EscapeMarkdown(existing.Title)}\n{statusText}",
                        parseMode: ParseMode.Markdown,
                        replyMarkup: BuildItemKeyboard(existing),
                        cancellationToken: ct);
                    return;
                }

                var item = result.Item;
                var forwarded = sourceChatTitle != null ? $"\nИсточник: {EscapeMarkdown(sourceChatTitle)}" : "";
                var msg = await _bot.SendMessage(chatId,
                    $"🔗 Сохранена ссылка `#{item.ItemNumber}` — обрабатываю...{forwarded}",
                    parseMode: ParseMode.Markdown, cancellationToken: ct);

                _ = SendProcessingResultAsync(telegramId, chatId, item.Id, msg.MessageId, ct);
            }
        }
        else
        {
            var result = await _api.CreateItemAsync(telegramId, new CreateItemApiRequest
            {
                Type = "Note",
                Content = text,
                TelegramChatId = chatId
            });

            if (result is not null)
            {
                var item = result.Item;
                var forwarded = sourceChatTitle != null ? $"\nИсточник: {EscapeMarkdown(sourceChatTitle)}" : "";
                await _bot.SendMessage(chatId,
                    FormatItemCard(item) + forwarded,
                    parseMode: ParseMode.Markdown,
                    replyMarkup: BuildItemKeyboard(item),
                    cancellationToken: ct);
            }
        }
    }

    private async Task HandlePdfMessage(long telegramId, long chatId, string fileName, Message message, CancellationToken ct)
    {
        var result = await _api.CreateItemAsync(telegramId, new CreateItemApiRequest
        {
            Type = "Pdf",
            Title = fileName,
            TelegramChatId = chatId
        });

        if (result is not null)
        {
            var item = result.Item;
            var msg = await _bot.SendMessage(chatId,
                $"📄 Сохранён PDF `#{item.ItemNumber}`: {EscapeMarkdown(item.Title)} — обрабатываю...",
                parseMode: ParseMode.Markdown, cancellationToken: ct);

            _ = SendProcessingResultAsync(telegramId, chatId, item.Id, msg.MessageId, ct);
        }
    }

    private async Task HandleSearch(long telegramId, long chatId, string query, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(query))
        {
            await _bot.SendMessage(chatId, "Использование: /search <запрос>", cancellationToken: ct);
            return;
        }

        var results = await _api.SearchAsync(telegramId, query);
        if (results.Count == 0)
        {
            await _bot.SendMessage(chatId, "Ничего не найдено.", cancellationToken: ct);
            return;
        }

        var lines = results.Take(10).Select(r =>
        {
            var tags = r.Tags.Count > 0 ? $" {string.Join(" ", r.Tags.Select(t => $"#{t}"))}" : "";
            var url = !string.IsNullOrEmpty(r.SourceUrl) ? $"\n  {r.SourceUrl}" : "";
            return $"• `#{r.ItemNumber}` {EscapeMarkdown(r.Title)}{tags}{url}";
        });

        await _bot.SendMessage(chatId,
            $"Найдено {results.Count}:\n\n{string.Join("\n\n", lines)}",
            parseMode: ParseMode.Markdown, cancellationToken: ct);
    }

    private async Task HandleQueue(long telegramId, long chatId, CancellationToken ct)
    {
        var items = await _api.GetItemsAsync(telegramId, "Unread");
        if (items.Count == 0)
        {
            await _bot.SendMessage(chatId, "Очередь чтения пуста!", cancellationToken: ct);
            return;
        }

        var lines = items.Take(10).Select(i =>
        {
            var time = i.ReadingTimeMinutes.HasValue ? $" (~{i.ReadingTimeMinutes} мин)" : "";
            var star = i.IsImportant ? " ⭐" : "";
            return $"• `#{i.ItemNumber}` {EscapeMarkdown(i.Title)}{time}{star}";
        });

        await _bot.SendMessage(chatId,
            $"Очередь чтения ({items.Count}):\n\n{string.Join("\n\n", lines)}",
            parseMode: ParseMode.Markdown, cancellationToken: ct);
    }

    private async Task HandleRandom(long telegramId, long chatId, CancellationToken ct)
    {
        var item = await _api.GetRandomItemAsync(telegramId);
        if (item is null)
        {
            await _bot.SendMessage(chatId, "У вас пока нет сохранённых элементов.", cancellationToken: ct);
            return;
        }

        await _bot.SendMessage(chatId,
            $"🎲 Случайный элемент:\n\n{FormatItemCard(item)}",
            parseMode: ParseMode.Markdown,
            replyMarkup: BuildItemKeyboard(item),
            cancellationToken: ct);
    }

    private async Task HandleImportant(long telegramId, long chatId, CancellationToken ct)
    {
        var items = await _api.GetImportantItemsAsync(telegramId);
        if (items.Count == 0)
        {
            await _bot.SendMessage(chatId, "Нет важных элементов. Используйте кнопку ⭐ чтобы отметить.",
                cancellationToken: ct);
            return;
        }

        var lines = items.Take(10).Select(i =>
        {
            var time = i.ReadingTimeMinutes.HasValue ? $" (~{i.ReadingTimeMinutes} мин)" : "";
            return $"• `#{i.ItemNumber}` {EscapeMarkdown(i.Title)}{time}";
        });

        await _bot.SendMessage(chatId,
            $"⭐ Важные ({items.Count}):\n\n{string.Join("\n\n", lines)}",
            parseMode: ParseMode.Markdown, cancellationToken: ct);
    }

    private async Task HandleStats(long telegramId, long chatId, CancellationToken ct)
    {
        var stats = await _api.GetStatsAsync(telegramId);
        if (stats is null)
        {
            await _bot.SendMessage(chatId, "Не удалось получить статистику.", cancellationToken: ct);
            return;
        }

        await _bot.SendMessage(chatId,
            "📊 Ваша статистика:\n\n" +
            $"Всего элементов: {stats.TotalItems}\n" +
            $"  🔗 Ссылок: {stats.LinkCount}\n" +
            $"  📝 Заметок: {stats.NoteCount}\n" +
            $"  📄 PDF: {stats.PdfCount}\n" +
            $"📬 Непрочитано: {stats.UnreadCount}\n" +
            $"⭐ Важных: {stats.ImportantCount}",
            cancellationToken: ct);
    }

    private async Task HandleMarkStatus(long telegramId, long chatId, string args, string status, CancellationToken ct)
    {
        var resolved = await ResolveItemAsync(telegramId, args.Trim(), ct);
        if (resolved is null)
        {
            var cmd = status == "Completed" ? "mark_read" : "mark_reading";
            await _bot.SendMessage(chatId, $"Использование: /{cmd} #N  (напр. /{cmd} #3)",
                cancellationToken: ct);
            return;
        }

        var item = await _api.UpdateStatusAsync(telegramId, resolved.Id, status);
        if (item is null)
        {
            await _bot.SendMessage(chatId, "Элемент не найден.", cancellationToken: ct);
            return;
        }

        var statusText = status == "Completed" ? "прочитано ✓" : "читаю 📖";
        await _bot.SendMessage(chatId,
            $"`#{item.ItemNumber}` \"{EscapeMarkdown(item.Title)}\" — {statusText}",
            parseMode: ParseMode.Markdown, cancellationToken: ct);
    }

    private async Task HandleTag(long telegramId, long chatId, string args, CancellationToken ct)
    {
        var parts = args.Split(' ', 2);
        if (parts.Length < 2)
        {
            await _bot.SendMessage(chatId, "Использование: /tag #N тег  (напр. /tag #3 backend)",
                cancellationToken: ct);
            return;
        }

        var resolved = await ResolveItemAsync(telegramId, parts[0], ct);
        if (resolved is null)
        {
            await _bot.SendMessage(chatId, "Элемент не найден. Используйте #N (напр. /tag #3 backend)",
                cancellationToken: ct);
            return;
        }

        var tagName = parts[1].Trim().TrimStart('#');
        var item = await _api.AddTagAsync(telegramId, resolved.Id, tagName);
        if (item is null)
        {
            await _bot.SendMessage(chatId, "Элемент не найден.", cancellationToken: ct);
            return;
        }

        await _bot.SendMessage(chatId,
            $"Тег #{tagName} добавлен к `#{item.ItemNumber}` \"{EscapeMarkdown(item.Title)}\"\nТеги: {string.Join(", ", item.Tags.Select(t => $"#{t}"))}",
            parseMode: ParseMode.Markdown, cancellationToken: ct);
    }

    private async Task HandleDelete(long telegramId, long chatId, string args, CancellationToken ct)
    {
        var resolved = await ResolveItemAsync(telegramId, args.Trim(), ct);
        if (resolved is null)
        {
            await _bot.SendMessage(chatId, "Использование: /delete #N  (напр. /delete #3)",
                cancellationToken: ct);
            return;
        }

        var item = await _api.SoftDeleteAsync(telegramId, resolved.Id);
        if (item is null)
        {
            await _bot.SendMessage(chatId, "Элемент не найден.", cancellationToken: ct);
            return;
        }

        await _bot.SendMessage(chatId,
            $"🗑 Удалено `#{item.ItemNumber}` \"{EscapeMarkdown(item.Title)}\"\n/restore #{item.ItemNumber} — восстановить",
            parseMode: ParseMode.Markdown, cancellationToken: ct);
    }

    private async Task HandleRestore(long telegramId, long chatId, string args, CancellationToken ct)
    {
        var resolved = await ResolveItemAsync(telegramId, args.Trim(), ct);
        if (resolved is null)
        {
            await _bot.SendMessage(chatId, "Использование: /restore #N  (напр. /restore #3)",
                cancellationToken: ct);
            return;
        }

        var item = await _api.RestoreAsync(telegramId, resolved.Id);
        if (item is null)
        {
            await _bot.SendMessage(chatId, "Элемент не найден.", cancellationToken: ct);
            return;
        }

        await _bot.SendMessage(chatId,
            $"♻️ Восстановлено `#{item.ItemNumber}` \"{EscapeMarkdown(item.Title)}\"",
            parseMode: ParseMode.Markdown, cancellationToken: ct);
    }

    private async Task HandleDigest(long telegramId, long chatId, CancellationToken ct)
    {
        var digest = await _api.GetDigestAsync(telegramId);
        if (digest is null)
        {
            await _bot.SendMessage(chatId, "Не удалось сформировать дайджест.", cancellationToken: ct);
            return;
        }

        var tagsLine = digest.TopTags.Count > 0
            ? $"Топ теги: {string.Join(" ", digest.TopTags.Select(t => $"#{t.Name}"))}"
            : "Тегов пока нет";

        await _bot.SendMessage(chatId,
            "📋 Дайджест за неделю:\n\n" +
            $"  🔗 {digest.ArticleCount} ссылок\n" +
            $"  📝 {digest.NoteCount} заметок\n" +
            $"  📄 {digest.PdfCount} PDF\n\n" +
            $"{tagsLine}\n" +
            $"📬 Непрочитано: {digest.UnreadCount}\n" +
            $"⏱ Примерное время чтения: {digest.EstimatedReadingTimeMinutes} мин",
            cancellationToken: ct);
    }

    private async Task<ApiItemResponse?> ResolveItemAsync(long telegramId, string input, CancellationToken ct)
    {
        var trimmed = input.TrimStart('#');
        if (!int.TryParse(trimmed, out var number)) return null;
        return await _api.GetItemByNumberAsync(telegramId, number);
    }

    private async Task SendProcessingResultAsync(long telegramId, long chatId, Guid itemId, int messageId, CancellationToken ct)
    {
        try
        {
            await Task.Delay(TimeSpan.FromSeconds(10), ct);
            var updated = await _api.GetItemByIdAsync(telegramId, itemId);
            if (updated is null) return;

            try
            {
                await _bot.EditMessageText(chatId, messageId,
                    FormatItemCard(updated),
                    parseMode: ParseMode.Markdown,
                    replyMarkup: BuildItemKeyboard(updated),
                    cancellationToken: ct);
            }
            catch
            {
                await _bot.SendMessage(chatId,
                    FormatItemCard(updated),
                    parseMode: ParseMode.Markdown,
                    replyMarkup: BuildItemKeyboard(updated),
                    cancellationToken: ct);
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to send processing result for item {ItemId}", itemId);
        }
    }

    private async Task UpdateItemMessage(long chatId, int messageId, ApiItemResponse item, CancellationToken ct)
    {
        try
        {
            await _bot.EditMessageText(chatId, messageId,
                FormatItemCard(item),
                parseMode: ParseMode.Markdown,
                replyMarkup: BuildItemKeyboard(item),
                cancellationToken: ct);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to update message for item #{ItemNumber}", item.ItemNumber);
        }
    }

    private static string FormatItemCard(ApiItemResponse item)
    {
        var typeIcon = item.Type switch
        {
            "Link" => "🔗",
            "Note" => "📝",
            "Pdf" => "📄",
            _ => "📌"
        };

        var star = item.IsImportant ? " ⭐" : "";
        var title = $"{typeIcon} `#{item.ItemNumber}` *{EscapeMarkdown(item.Title)}*{star}";

        var parts = new List<string> { title };

        if (!string.IsNullOrWhiteSpace(item.Summary))
            parts.Add(item.Summary);

        if (!string.IsNullOrEmpty(item.SourceUrl))
            parts.Add(item.SourceUrl);

        if (item.ReadingTimeMinutes.HasValue)
            parts.Add($"⏱ ~{item.ReadingTimeMinutes} мин");

        if (item.Tags.Count > 0)
            parts.Add(string.Join(" ", item.Tags.Select(t => $"#{t}")));

        return string.Join("\n", parts);
    }

    private static InlineKeyboardMarkup BuildItemKeyboard(ApiItemResponse item)
    {
        var starLabel = item.IsImportant ? "★ Важное" : "☆ Важное";
        return new InlineKeyboardMarkup(new[]
        {
            new[]
            {
                InlineKeyboardButton.WithCallbackData(starLabel, $"important:{item.Id}"),
                InlineKeyboardButton.WithCallbackData("✓ Прочитано", $"read:{item.Id}"),
            },
            new[]
            {
                InlineKeyboardButton.WithCallbackData("🗑 Удалить", $"delete:{item.Id}"),
            }
        });
    }

    private static string FormatTimeAgo(DateTime createdAt)
    {
        var span = DateTime.UtcNow - createdAt;
        if (span.TotalMinutes < 5) return "только что";
        if (span.TotalHours < 1) return $"{(int)span.TotalMinutes} мин назад";
        if (span.TotalDays < 1) return $"{(int)span.TotalHours} ч назад";
        if (span.TotalDays < 30) return $"{(int)span.TotalDays} дн назад";
        if (span.TotalDays < 365) return $"{(int)(span.TotalDays / 30)} мес назад";
        return $"{(int)(span.TotalDays / 365)} г назад";
    }

    private static string EscapeMarkdown(string text)
    {
        return text
            .Replace("_", "\\_")
            .Replace("*", "\\*")
            .Replace("[", "\\[")
            .Replace("`", "\\`");
    }
}
