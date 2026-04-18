using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using PKB.Application.Interfaces;

namespace PKB.Infrastructure.AiProviders;

public class OpenRouterTextGenerator : IAiTextGenerator
{
    private readonly HttpClient _http;
    private readonly string _cheapModel;
    private readonly string _smartModel;
    private readonly ILogger<OpenRouterTextGenerator> _logger;

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
    };

    public OpenRouterTextGenerator(
        HttpClient http,
        IConfiguration config,
        ILogger<OpenRouterTextGenerator> logger)
    {
        _http = http;
        _logger = logger;
        _cheapModel = config["AiProviders:OpenRouter:CheapModel"] ?? "meta-llama/llama-3.1-8b-instruct:free";
        _smartModel = config["AiProviders:OpenRouter:SmartModel"] ?? "meta-llama/llama-3.1-8b-instruct:free";
    }

    public async Task<string> GenerateAsync(
        string systemPrompt,
        string userMessage,
        AiModelTier tier = AiModelTier.Cheap,
        CancellationToken ct = default)
    {
        var model = tier == AiModelTier.Smart ? _smartModel : _cheapModel;
        var sw = System.Diagnostics.Stopwatch.StartNew();

        var request = new
        {
            model,
            messages = new object[]
            {
                new { role = "system", content = systemPrompt },
                new { role = "user", content = userMessage }
            },
            max_tokens = 1024,
            temperature = 0.3
        };

        var response = await _http.PostAsJsonAsync(
            "https://openrouter.ai/api/v1/chat/completions",
            request, JsonOptions, ct);

        sw.Stop();

        if (!response.IsSuccessStatusCode)
        {
            var errorBody = await response.Content.ReadAsStringAsync(ct);
            _logger.LogError("OpenRouter API error {StatusCode}: {Body}",
                (int)response.StatusCode, errorBody);
            throw new InvalidOperationException(
                $"OpenRouter returned {(int)response.StatusCode}: {errorBody}");
        }

        var result = await response.Content.ReadFromJsonAsync<OpenRouterResponse>(JsonOptions, ct);
        var text = result?.Choices?.FirstOrDefault()?.Message?.Content ?? string.Empty;

        _logger.LogInformation(
            "AI call: provider=OpenRouter model={Model} tier={Tier} duration={Duration}ms inputChars={InputChars}",
            model, tier, sw.ElapsedMilliseconds, systemPrompt.Length + userMessage.Length);

        return text.Trim();
    }
}

internal class OpenRouterResponse
{
    public List<OpenRouterChoice>? Choices { get; set; }
}

internal class OpenRouterChoice
{
    public OpenRouterMessage? Message { get; set; }
}

internal class OpenRouterMessage
{
    public string? Content { get; set; }
}
