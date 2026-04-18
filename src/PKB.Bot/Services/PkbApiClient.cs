using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace PKB.Bot.Services;

public class PkbApiClient
{
    private readonly HttpClient _http;
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        Converters = { new JsonStringEnumConverter() }
    };

    public PkbApiClient(HttpClient http)
    {
        _http = http;
    }

    private void SetTelegramId(long telegramId)
    {
        _http.DefaultRequestHeaders.Remove("X-User-TelegramId");
        _http.DefaultRequestHeaders.Add("X-User-TelegramId", telegramId.ToString());
    }

    public async Task<ApiCreateItemResult?> CreateItemAsync(long telegramId, CreateItemApiRequest request)
    {
        SetTelegramId(telegramId);
        var response = await _http.PostAsJsonAsync("/api/items", request, JsonOptions);
        if (!response.IsSuccessStatusCode)
        {
            var body = await response.Content.ReadAsStringAsync();
            throw new HttpRequestException(
                $"API returned {(int)response.StatusCode}: {body}");
        }
        return await response.Content.ReadFromJsonAsync<ApiCreateItemResult>(JsonOptions);
    }

    public async Task<ApiItemResponse?> GetItemByIdAsync(long telegramId, Guid itemId)
    {
        SetTelegramId(telegramId);
        var response = await _http.GetAsync($"/api/items/{itemId}");
        if (!response.IsSuccessStatusCode) return null;
        return await response.Content.ReadFromJsonAsync<ApiItemResponse>(JsonOptions);
    }

    public async Task<ApiItemResponse?> GetItemByNumberAsync(long telegramId, int number)
    {
        SetTelegramId(telegramId);
        var response = await _http.GetAsync($"/api/items/number/{number}");
        if (!response.IsSuccessStatusCode) return null;
        return await response.Content.ReadFromJsonAsync<ApiItemResponse>(JsonOptions);
    }

    public async Task<List<ApiItemResponse>> GetItemsAsync(long telegramId, string? status = null, int page = 1)
    {
        SetTelegramId(telegramId);
        var url = $"/api/items?page={page}&pageSize=10";
        if (!string.IsNullOrEmpty(status))
            url += $"&status={status}";
        var response = await _http.GetAsync(url);
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<List<ApiItemResponse>>(JsonOptions) ?? new();
    }

    public async Task<ApiItemResponse?> UpdateStatusAsync(long telegramId, Guid itemId, string status)
    {
        SetTelegramId(telegramId);
        var response = await _http.PatchAsJsonAsync($"/api/items/{itemId}/status", new { status }, JsonOptions);
        if (!response.IsSuccessStatusCode) return null;
        return await response.Content.ReadFromJsonAsync<ApiItemResponse>(JsonOptions);
    }

    public async Task<ApiItemResponse?> AddTagAsync(long telegramId, Guid itemId, string tagName)
    {
        SetTelegramId(telegramId);
        var response = await _http.PostAsJsonAsync($"/api/items/{itemId}/tags", new { tagName }, JsonOptions);
        if (!response.IsSuccessStatusCode) return null;
        return await response.Content.ReadFromJsonAsync<ApiItemResponse>(JsonOptions);
    }

    public async Task<ApiItemResponse?> GetRandomItemAsync(long telegramId)
    {
        SetTelegramId(telegramId);
        var response = await _http.GetAsync("/api/items/random");
        if (!response.IsSuccessStatusCode) return null;
        return await response.Content.ReadFromJsonAsync<ApiItemResponse>(JsonOptions);
    }

    public async Task<List<ApiItemResponse>> GetImportantItemsAsync(long telegramId, int page = 1)
    {
        SetTelegramId(telegramId);
        var response = await _http.GetAsync($"/api/items/important?page={page}&pageSize=10");
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<List<ApiItemResponse>>(JsonOptions) ?? new();
    }

    public async Task<ApiItemResponse?> ToggleImportantAsync(long telegramId, Guid itemId)
    {
        SetTelegramId(telegramId);
        var response = await _http.PostAsync($"/api/items/{itemId}/toggle-important", null);
        if (!response.IsSuccessStatusCode) return null;
        return await response.Content.ReadFromJsonAsync<ApiItemResponse>(JsonOptions);
    }

    public async Task<ApiItemResponse?> SoftDeleteAsync(long telegramId, Guid itemId)
    {
        SetTelegramId(telegramId);
        var response = await _http.PostAsync($"/api/items/{itemId}/delete", null);
        if (!response.IsSuccessStatusCode) return null;
        return await response.Content.ReadFromJsonAsync<ApiItemResponse>(JsonOptions);
    }

    public async Task<ApiItemResponse?> RestoreAsync(long telegramId, Guid itemId)
    {
        SetTelegramId(telegramId);
        var response = await _http.PostAsync($"/api/items/{itemId}/restore", null);
        if (!response.IsSuccessStatusCode) return null;
        return await response.Content.ReadFromJsonAsync<ApiItemResponse>(JsonOptions);
    }

    public async Task<ApiStatsResponse?> GetStatsAsync(long telegramId)
    {
        SetTelegramId(telegramId);
        var response = await _http.GetAsync("/api/items/stats");
        if (!response.IsSuccessStatusCode) return null;
        return await response.Content.ReadFromJsonAsync<ApiStatsResponse>(JsonOptions);
    }

    public async Task<List<ApiSearchResult>> SearchAsync(long telegramId, string query)
    {
        SetTelegramId(telegramId);
        var response = await _http.GetAsync($"/api/search?q={Uri.EscapeDataString(query)}");
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<List<ApiSearchResult>>(JsonOptions) ?? new();
    }

    public async Task<ApiDigestResponse?> GetDigestAsync(long telegramId)
    {
        SetTelegramId(telegramId);
        var response = await _http.GetAsync("/api/analytics/digest");
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<ApiDigestResponse>(JsonOptions);
    }
}

public class ApiCreateItemResult
{
    public ApiItemResponse Item { get; set; } = null!;
    public bool IsDuplicate { get; set; }
    public ApiItemResponse? ExistingItem { get; set; }
}

public class CreateItemApiRequest
{
    public string Type { get; set; } = string.Empty;
    public string? SourceUrl { get; set; }
    public string? Content { get; set; }
    public string? Title { get; set; }
    public long? TelegramChatId { get; set; }
}

public class ApiItemResponse
{
    public Guid Id { get; set; }
    public int ItemNumber { get; set; }
    public string Type { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string? Content { get; set; }
    public string? SourceUrl { get; set; }
    public string? Summary { get; set; }
    public int? ReadingTimeMinutes { get; set; }
    public string Status { get; set; } = string.Empty;
    public string ProcessingStatus { get; set; } = string.Empty;
    public bool IsImportant { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? DeletedAt { get; set; }
    public List<string> Tags { get; set; } = new();
}

public class ApiSearchResult
{
    public Guid Id { get; set; }
    public int ItemNumber { get; set; }
    public string Title { get; set; } = string.Empty;
    public string? SourceUrl { get; set; }
    public string Type { get; set; } = string.Empty;
    public List<string> Tags { get; set; } = new();
    public DateTime CreatedAt { get; set; }
}

public class ApiStatsResponse
{
    public int TotalItems { get; set; }
    public int LinkCount { get; set; }
    public int NoteCount { get; set; }
    public int PdfCount { get; set; }
    public int UnreadCount { get; set; }
    public int ImportantCount { get; set; }
}

public class ApiDigestResponse
{
    public int TotalItems { get; set; }
    public int ArticleCount { get; set; }
    public int NoteCount { get; set; }
    public int PdfCount { get; set; }
    public int UnreadCount { get; set; }
    public int EstimatedReadingTimeMinutes { get; set; }
    public List<ApiTagCount> TopTags { get; set; } = new();
}

public class ApiTagCount
{
    public string Name { get; set; } = string.Empty;
    public int Count { get; set; }
}
