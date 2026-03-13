using Hangfire;
using PKB.Application;
using PKB.Application.Services;
using PKB.Infrastructure;
using PKB.Workers.Jobs;

var builder = Host.CreateApplicationBuilder(args);

builder.Services.AddApplication();
builder.Services.AddInfrastructure(builder.Configuration);

// Register job implementations
builder.Services.AddScoped<IExtractArticleTextJob, ExtractArticleTextJob>();
builder.Services.AddScoped<IGenerateTagsJob, GenerateTagsJob>();
builder.Services.AddScoped<IIndexItemForSearchJob, IndexItemForSearchJob>();
builder.Services.AddScoped<GenerateWeeklyDigestJob>();

var host = builder.Build();

// Register recurring jobs
using (var scope = host.Services.CreateScope())
{
    var recurringJobs = scope.ServiceProvider.GetRequiredService<IRecurringJobManager>();
    recurringJobs.AddOrUpdate<GenerateWeeklyDigestJob>(
        "weekly-digest",
        j => j.ExecuteAsync(CancellationToken.None),
        Cron.Weekly(DayOfWeek.Monday, 9));
}

host.Run();
