using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using PKB.Application.Interfaces;

namespace PKB.Infrastructure.AiProviders;

public class OpenRouterEmbeddingGenerator : IAiEmbeddingGenerator
{
    private readonly HttpClient _http;
    private readonly string _model;
    private readonly ILogger<OpenRouterEmbeddingGenerator> _logger;

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
    };

    public int Dimensions { get; }

    public OpenRouterEmbeddingGenerator(
        HttpClient http,
        IConfiguration config,
        ILogger<OpenRouterEmbeddingGenerator> logger)
    {
        _http = http;
        _logger = logger;
        _model = config["AiProviders:OpenRouter:EmbeddingModel"] ?? "openai/text-embedding-3-small";
        Dimensions = int.TryParse(config["AiProviders:OpenRouter:EmbeddingDimensions"], out var dims) ? dims : 1536;
    }

    public async Task<float[]> GenerateEmbeddingAsync(string text, CancellationToken ct = default)
    {
        var sw = System.Diagnostics.Stopwatch.StartNew();

        var request = new { model = _model, input = text };
        var response = await _http.PostAsJsonAsync(
            "https://openrouter.ai/api/v1/embeddings",
            request, JsonOptions, ct);

        sw.Stop();

        if (!response.IsSuccessStatusCode)
        {
            var errorBody = await response.Content.ReadAsStringAsync(ct);
            _logger.LogError("OpenRouter embedding error {StatusCode}: {Body}",
                (int)response.StatusCode, errorBody);
            throw new InvalidOperationException(
                $"OpenRouter embedding returned {(int)response.StatusCode}: {errorBody}");
        }

        var result = await response.Content.ReadFromJsonAsync<EmbeddingResponse>(JsonOptions, ct);
        var embedding = result?.Data?.FirstOrDefault()?.Embedding ?? Array.Empty<float>();

        _logger.LogInformation(
            "Embedding call: provider=OpenRouter model={Model} duration={Duration}ms inputChars={InputChars}",
            _model, sw.ElapsedMilliseconds, text.Length);

        return embedding;
    }
}

internal class EmbeddingResponse
{
    public List<EmbeddingData>? Data { get; set; }
}

internal class EmbeddingData
{
    public float[]? Embedding { get; set; }
}
