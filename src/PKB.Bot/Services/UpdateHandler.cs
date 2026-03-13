using System.Text.RegularExpressions;
using Microsoft.Extensions.Logging;
using Telegram.Bot;
using Telegram.Bot.Types;
using Telegram.Bot.Types.Enums;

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
        if (update.Message is not { } message) return;
        if (message.From is null) return;

        var telegramId = message.From.Id;
        var chatId = message.Chat.Id;
        var text = message.Text ?? string.Empty;

        try
        {
            if (text.StartsWith('/'))
            {
                await HandleCommand(telegramId, chatId, text, ct);
            }
            else if (message.Document is { } doc && doc.MimeType == "application/pdf")
            {
                await HandlePdfMessage(telegramId, chatId, doc.FileName ?? "document.pdf", ct);
            }
            else if (!string.IsNullOrWhiteSpace(text))
            {
                await HandleTextMessage(telegramId, chatId, text, ct);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error handling update from user {TelegramId}", telegramId);
            await _bot.SendMessage(chatId, "Something went wrong. Please try again.", cancellationToken: ct);
        }
    }

    private async Task HandleCommand(long telegramId, long chatId, string text, CancellationToken ct)
    {
        var parts = text.Split(' ', 2);
        var command = parts[0].ToLowerInvariant().Split('@')[0]; // Handle @botname suffix
        var args = parts.Length > 1 ? parts[1].Trim() : string.Empty;

        switch (command)
        {
            case "/start":
                await _bot.SendMessage(chatId,
                    "Welcome to your Personal Knowledge Bot!\n\n" +
                    "Send me links, notes, or files and I'll organize them for you.\n\n" +
                    "Commands:\n" +
                    "/search <query> - Search your knowledge base\n" +
                    "/queue - Show unread items\n" +
                    "/mark_read <id> - Mark item as read\n" +
                    "/mark_reading <id> - Mark item as currently reading\n" +
                    "/tag <id> <tag> - Add a tag to an item\n" +
                    "/digest - Get your weekly digest\n" +
                    "/help - Show this help message",
                    cancellationToken: ct);
                break;

            case "/help":
                await _bot.SendMessage(chatId,
                    "Send me any link or text and I'll save it.\n\n" +
                    "/search <query> - Search your items\n" +
                    "/queue - Show unread items\n" +
                    "/mark_read <id> - Mark as completed\n" +
                    "/mark_reading <id> - Mark as reading\n" +
                    "/tag <id> <tag> - Tag an item\n" +
                    "/digest - Weekly summary",
                    cancellationToken: ct);
                break;

            case "/search":
                await HandleSearch(telegramId, chatId, args, ct);
                break;

            case "/queue":
                await HandleQueue(telegramId, chatId, ct);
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

            case "/digest":
                await HandleDigest(telegramId, chatId, ct);
                break;

            default:
                await _bot.SendMessage(chatId, "Unknown command. Type /help for available commands.",
                    cancellationToken: ct);
                break;
        }
    }

    private async Task HandleTextMessage(long telegramId, long chatId, string text, CancellationToken ct)
    {
        var urlMatch = UrlRegex.Match(text);

        if (urlMatch.Success)
        {
            var item = await _api.CreateItemAsync(telegramId, new CreateItemApiRequest
            {
                Type = "Link",
                SourceUrl = urlMatch.Value,
                TelegramChatId = chatId
            });

            if (item is not null)
            {
                await _bot.SendMessage(chatId,
                    $"Saved link `#{item.ItemNumber}` — processing metadata...",
                    parseMode: ParseMode.Markdown, cancellationToken: ct);

                _ = SendProcessingResultAsync(telegramId, chatId, item.Id, ct);
            }
        }
        else
        {
            var item = await _api.CreateItemAsync(telegramId, new CreateItemApiRequest
            {
                Type = "Note",
                Content = text,
                TelegramChatId = chatId
            });

            if (item is not null)
            {
                await _bot.SendMessage(chatId,
                    $"Saved note `#{item.ItemNumber}`: {item.Title}",
                    parseMode: ParseMode.Markdown, cancellationToken: ct);
            }
        }
    }

    private async Task HandleSearch(long telegramId, long chatId, string query, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(query))
        {
            await _bot.SendMessage(chatId, "Usage: /search <query>", cancellationToken: ct);
            return;
        }

        var results = await _api.SearchAsync(telegramId, query);
        if (results.Count == 0)
        {
            await _bot.SendMessage(chatId, "No results found.", cancellationToken: ct);
            return;
        }

        var lines = results.Take(10).Select(r =>
        {
            var tags = r.Tags.Count > 0 ? $" {string.Join(" ", r.Tags.Select(t => $"#{t}"))}" : "";
            var url = !string.IsNullOrEmpty(r.SourceUrl) ? $"\n  {r.SourceUrl}" : "";
            return $"- `#{r.ItemNumber}` {r.Title}{tags}{url}";
        });

        await _bot.SendMessage(chatId,
            $"Found {results.Count} result(s):\n\n{string.Join("\n\n", lines)}",
            parseMode: ParseMode.Markdown, cancellationToken: ct);
    }

    private async Task HandleQueue(long telegramId, long chatId, CancellationToken ct)
    {
        var items = await _api.GetItemsAsync(telegramId, "Unread");
        if (items.Count == 0)
        {
            await _bot.SendMessage(chatId, "Your reading queue is empty!", cancellationToken: ct);
            return;
        }

        var lines = items.Take(10).Select(i =>
        {
            var time = i.ReadingTimeMinutes.HasValue ? $" (~{i.ReadingTimeMinutes}min)" : "";
            return $"- `#{i.ItemNumber}` {i.Title}{time}";
        });

        await _bot.SendMessage(chatId,
            $"Reading queue ({items.Count} items):\n\n{string.Join("\n\n", lines)}",
            parseMode: ParseMode.Markdown, cancellationToken: ct);
    }

    private async Task HandleMarkStatus(long telegramId, long chatId, string args, string status, CancellationToken ct)
    {
        var resolved = await ResolveItemAsync(telegramId, args.Trim(), ct);
        if (resolved is null)
        {
            await _bot.SendMessage(chatId, $"Usage: /mark_{status.ToLower()} #<number>  (e.g. /mark_read #3)",
                cancellationToken: ct);
            return;
        }

        var item = await _api.UpdateStatusAsync(telegramId, resolved.Id, status);
        if (item is null)
        {
            await _bot.SendMessage(chatId, "Item not found.", cancellationToken: ct);
            return;
        }

        await _bot.SendMessage(chatId, $"Marked `#{item.ItemNumber}` \"{item.Title}\" as {status}.",
            parseMode: ParseMode.Markdown, cancellationToken: ct);
    }

    private async Task HandleTag(long telegramId, long chatId, string args, CancellationToken ct)
    {
        var parts = args.Split(' ', 2);
        if (parts.Length < 2)
        {
            await _bot.SendMessage(chatId, "Usage: /tag #<number> <tag_name>  (e.g. /tag #3 backend)",
                cancellationToken: ct);
            return;
        }

        var resolved = await ResolveItemAsync(telegramId, parts[0], ct);
        if (resolved is null)
        {
            await _bot.SendMessage(chatId, "Item not found. Use #<number> (e.g. /tag #3 backend)",
                cancellationToken: ct);
            return;
        }

        var tagName = parts[1].Trim().TrimStart('#');
        var item = await _api.AddTagAsync(telegramId, resolved.Id, tagName);
        if (item is null)
        {
            await _bot.SendMessage(chatId, "Item not found.", cancellationToken: ct);
            return;
        }

        await _bot.SendMessage(chatId,
            $"Added tag #{tagName} to `#{item.ItemNumber}` \"{item.Title}\".\nAll tags: {string.Join(", ", item.Tags.Select(t => $"#{t}"))}",
            parseMode: ParseMode.Markdown, cancellationToken: ct);
    }

    // Resolves "#3" or "3" to an ApiItemResponse, or null if invalid
    private async Task<ApiItemResponse?> ResolveItemAsync(long telegramId, string input, CancellationToken ct)
    {
        var trimmed = input.TrimStart('#');
        if (!int.TryParse(trimmed, out var number)) return null;
        return await _api.GetItemByNumberAsync(telegramId, number);
    }

    private async Task SendProcessingResultAsync(long telegramId, long chatId, Guid itemId, CancellationToken ct)
    {
        try
        {
            await Task.Delay(TimeSpan.FromSeconds(8), ct);
            var updated = await _api.GetItemByIdAsync(telegramId, itemId);
            if (updated is null) return;

            var tags = updated.Tags.Count > 0
                ? $"\nTags: {string.Join(" ", updated.Tags.Select(t => $"#{t}"))}"
                : string.Empty;
            var time = updated.ReadingTimeMinutes.HasValue
                ? $"\nReading time: ~{updated.ReadingTimeMinutes}min"
                : string.Empty;

            await _bot.SendMessage(chatId,
                $"Processed `#{updated.ItemNumber}`: *{updated.Title}*{time}{tags}",
                parseMode: ParseMode.Markdown, cancellationToken: ct);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to send processing result for item {ItemId}", itemId);
        }
    }

    private async Task HandlePdfMessage(long telegramId, long chatId, string fileName, CancellationToken ct)
    {
        var item = await _api.CreateItemAsync(telegramId, new CreateItemApiRequest
        {
            Type = "Pdf",
            Title = fileName,
            TelegramChatId = chatId
        });

        if (item is not null)
            await _bot.SendMessage(chatId,
                $"Saved PDF `#{item.ItemNumber}`: {item.Title}",
                parseMode: ParseMode.Markdown, cancellationToken: ct);
    }

    private async Task HandleDigest(long telegramId, long chatId, CancellationToken ct)
    {
        var digest = await _api.GetDigestAsync(telegramId);
        if (digest is null)
        {
            await _bot.SendMessage(chatId, "Could not generate digest.", cancellationToken: ct);
            return;
        }

        var tagsLine = digest.TopTags.Count > 0
            ? $"Top tags: {string.Join(" ", digest.TopTags.Select(t => $"#{t.Name}"))}"
            : "No tags yet";

        var message = $"This week you saved:\n" +
                      $"  {digest.ArticleCount} articles\n" +
                      $"  {digest.NoteCount} notes\n" +
                      $"  {digest.PdfCount} PDFs\n\n" +
                      $"{tagsLine}\n" +
                      $"Unread: {digest.UnreadCount}\n" +
                      $"Estimated reading backlog: {digest.EstimatedReadingTimeMinutes}min";

        await _bot.SendMessage(chatId, message, cancellationToken: ct);
    }
}
