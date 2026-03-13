using DotNetEnv;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using PKB.Bot.Services;
using Telegram.Bot;

// Load .env from current directory or any parent directory
Env.TraversePath().Load(".env.dev");

var builder = Host.CreateApplicationBuilder(args);

var botToken =
    builder.Configuration["Telegram:BotToken"]
    ?? throw new InvalidOperationException("Telegram:BotToken is not configured");

var apiBaseUrl = builder.Configuration["PkbApi:BaseUrl"] ?? "http://localhost:5000";

builder.Services.AddSingleton<ITelegramBotClient>(new TelegramBotClient(botToken));

builder.Services.AddHttpClient<PkbApiClient>(client =>
{
    client.BaseAddress = new Uri(apiBaseUrl);
    client.Timeout = TimeSpan.FromSeconds(30);
});

builder.Services.AddSingleton<UpdateHandler>();
builder.Services.AddHostedService<BotHostedService>();

var host = builder.Build();
host.Run();
