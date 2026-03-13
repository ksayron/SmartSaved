using Hangfire;
using Hangfire.PostgreSql;
using Meilisearch;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using PKB.Application.Interfaces;
using PKB.Domain.Interfaces;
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
        services.AddScoped<ISearchService, MeilisearchService>();
        services.AddScoped<MeilisearchService>();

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
            client.DefaultRequestHeaders.Add("User-Agent", "PKB-Bot/1.0");
        });

        // Services
        services.AddScoped<IArticleExtractorService, AngleSharpArticleExtractor>();
        services.AddScoped<ITagGeneratorService, SimpleKeywordTagGenerator>();

        return services;
    }
}
