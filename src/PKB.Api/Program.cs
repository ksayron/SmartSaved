using Hangfire;
using Microsoft.EntityFrameworkCore;
using PKB.Api.Middleware;
using PKB.Application;
using PKB.Application.Services;
using PKB.Infrastructure;
using PKB.Infrastructure.Data;
using PKB.Infrastructure.Services;
using PKB.Workers.Jobs;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddApplication();
builder.Services.AddInfrastructure(builder.Configuration);

// Register Hangfire job implementations
builder.Services.AddScoped<IExtractArticleTextJob, ExtractArticleTextJob>();
builder.Services.AddScoped<IGenerateTagsJob, GenerateTagsJob>();
builder.Services.AddScoped<IGenerateSummaryJob, GenerateSummaryJob>();
builder.Services.AddScoped<IIndexItemForSearchJob, IndexItemForSearchJob>();
builder.Services.AddScoped<GenerateWeeklyDigestJob>();

// Register MediatR handlers from Workers assembly (event handlers live there)
builder.Services.AddMediatR(cfg => cfg.RegisterServicesFromAssembly(typeof(ExtractArticleTextJob).Assembly));
builder
    .Services.AddControllers()
    .AddJsonOptions(o =>
        o.JsonSerializerOptions.Converters.Add(
            new System.Text.Json.Serialization.JsonStringEnumConverter()
        )
    );
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

var app = builder.Build();

// Apply migrations and configure Meilisearch on startup
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<PkbDbContext>();
    await db.Database.MigrateAsync();

    var meilisearch = scope.ServiceProvider.GetRequiredService<MeilisearchService>();
    await meilisearch.ConfigureIndexAsync();
}

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseMiddleware<ExceptionHandlingMiddleware>();
app.UseMiddleware<UserResolutionMiddleware>();
app.UseHangfireDashboard("/hangfire");
app.MapControllers();

app.Run();
