using Hangfire;
using Hangfire.PostgreSql;
using Meilisearch;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using PKB.Application.Interfaces;
using PKB.Domain.Interfaces;
using PKB.Infrastructure.AiProviders;
using PKB.Infrastructure.Data;
using PKB.Infrastructure.Repositories;
using PKB.Infrastructure.Services;
using StackExchange.Redis;

namespace PKB.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration config)
    {
        // PostgreSQL + EF Core
        services.AddDbContext<PkbDbContext>(opts =>
            opts.UseNpgsql(config.GetConnectionString("PostgreSQL")));

        services.AddScoped<IUnitOfWork>(sp => sp.GetRequiredService<PkbDbContext>());

        // Repositories
        services.AddScoped<IUserRepository, UserRepository>();
        services.AddScoped<IKnowledgeItemRepository, KnowledgeItemRepository>();
        services.AddScoped<ITagRepository, TagRepository>();

        // Redis
        var redisConnectionString = config.GetConnectionString("Redis") ?? "localhost:6379";
        services.AddSingleton<IConnectionMultiplexer>(ConnectionMultiplexer.Connect(redisConnectionString));

        // Meilisearch
        var meilisearchUrl = config["Meilisearch:Url"] ?? "http://localhost:7700";
        var meilisearchKey = config["Meilisearch:ApiKey"] ?? "";
        services.AddSingleton(new MeilisearchClient(meilisearchUrl, meilisearchKey));
        services.AddScoped<MeilisearchService>();
        services.AddScoped<FtsSearchService>();
        services.AddScoped<ISearchService, CompositeSearchService>();

        // Hangfire
        services.AddHangfire(cfg => cfg
            .SetDataCompatibilityLevel(CompatibilityLevel.Version_180)
            .UseSimpleAssemblyNameTypeSerializer()
            .UseRecommendedSerializerSettings()
            .UsePostgreSqlStorage(opts =>
                opts.UseNpgsqlConnection(config.GetConnectionString("PostgreSQL"))));
        services.AddHangfireServer();

        // HTTP client for article extraction
        services.AddHttpClient("ArticleExtractor", client =>
        {
            client.Timeout = TimeSpan.FromSeconds(30);
            client.DefaultRequestHeaders.Add("User-Agent",
                "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/124.0.0.0 Safari/537.36");
            client.DefaultRequestHeaders.Add("Accept", "text/html,application/xhtml+xml,application/xml;q=0.9,*/*;q=0.8");
            client.DefaultRequestHeaders.Add("Accept-Language", "ru-RU,ru;q=0.9,en-US;q=0.8,en;q=0.7");
        });

        // AI Providers
        var aiProvider = config["AiProviders:TextGenerator"] ?? "OpenRouter";
        if (aiProvider == "OpenRouter")
        {
            var apiKey = config["AiProviders:OpenRouter:ApiKey"] ?? "";
            services.AddHttpClient<IAiTextGenerator, OpenRouterTextGenerator>(client =>
            {
                client.Timeout = TimeSpan.FromSeconds(60);
                if (!string.IsNullOrEmpty(apiKey))
                    client.DefaultRequestHeaders.Add("Authorization", $"Bearer {apiKey}");
            });
            services.AddHttpClient<IAiEmbeddingGenerator, OpenRouterEmbeddingGenerator>(client =>
            {
                client.Timeout = TimeSpan.FromSeconds(60);
                if (!string.IsNullOrEmpty(apiKey))
                    client.DefaultRequestHeaders.Add("Authorization", $"Bearer {apiKey}");
            });
        }

        // Services
        services.AddScoped<IArticleExtractorService, AngleSharpArticleExtractor>();
        services.AddScoped<ITagGeneratorService, SimpleKeywordTagGenerator>();

        return services;
    }
}
